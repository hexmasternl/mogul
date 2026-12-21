using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Mogul.Presentation.Viewing;
using Mogul.Presentation.Session;
using Mogul.Presentation.Weather;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Saving
{
    /// <summary>
    /// Saves the running game (game-save-game design §6–8). The snapshot is taken on the main thread (between
    /// simulation steps, as nothing else runs then); encoding and the file work run on a worker task: write
    /// <c>{slug}.mgl.tmp</c>, flush it to disk, then <c>File.Replace</c> it over <c>{slug}.mgl</c> keeping the previous
    /// file as <c>.mgl.bak</c>. One save runs at a time; requests made meanwhile are coalesced into one more save.
    /// Results come back on the main thread through <see cref="SaveHub.Completed"/>.
    /// </summary>
    [DefaultExecutionOrder(-200)] // Start after the presenters (-300) have attached, so a restore's events reach them
    public sealed partial class SaveService : MonoBehaviour, ISaveHandler
    {
        /// <summary>Autosave interval in unscaled real seconds (design §7).</summary>
        public const float DefaultAutosaveSeconds = 300f;

        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private CameraRig _rig;

        private string _directory;
        private Task<string> _writing;
        private SaveReason _writingReason;
        private readonly List<Action<SaveResult>> _writingCallbacks = new List<Action<SaveResult>>();
        private bool _pending;
        private SaveReason _pendingReason;
        private readonly List<Action<SaveResult>> _pendingCallbacks = new List<Action<SaveResult>>();
        private uint? _heightsCrc;

        /// <summary>The service in the loaded Game scene, if any.</summary>
        public static SaveService Current { get; private set; }

        /// <summary>Where saves go; <see cref="SavePaths.Directory"/> unless set (tests).</summary>
        public string Directory
        {
            get => _directory ?? SavePaths.Directory;
            set => _directory = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public CameraRig Rig
        {
            get => _rig;
            set => _rig = value;
        }

        public GameSession Session => _runner != null ? _runner.Session : null;

        public bool IsSaving => _writing != null;

        /// <summary>Saves written to disk since the scene started (tests).</summary>
        public int WritesCompleted { get; private set; }

        /// <summary>The last finished save's result.</summary>
        public SaveResult? LastResult { get; private set; }

        /// <summary>
        /// Test hook, run on the worker right after the temp file is flushed: throwing from it stops the writer there,
        /// as a crash or a kill would.
        /// </summary>
        public Action<string> AfterTempWritten { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            SaveHub.Reset();
        }

        private void Awake()
        {
            Current = this;
            SaveHub.Handler = this;
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<SimulationRunner>();
            }

            if (_rig == null)
            {
                _rig = FindFirstObjectByType<CameraRig>();
            }
        }

        private void Start()
        {
            LoadPending();
            AttachRename();
            RestartAutosave();
        }

        private void Update()
        {
            FinishWrite();
            TickAutosave(Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            DetachRename();
            if (Current == this)
            {
                Current = null;
            }

            if (ReferenceEquals(SaveHub.Handler, this))
            {
                SaveHub.Handler = null;
            }

            // A save still writing finishes on its worker; File.Replace keeps the old file until the new one is whole.
        }

        /// <summary>Starts a save, or queues one more after the running one (coalesced).</summary>
        public void Save(SaveReason reason, Action<SaveResult> done = null)
        {
            if (LoadFailed)
            {
                done?.Invoke(new SaveResult(reason, false, null, "the save could not be loaded, so nothing is saved"));
                return;
            }

            if (_writing != null)
            {
                if (!_pending || Priority(reason) > Priority(_pendingReason))
                {
                    _pendingReason = reason;
                }

                _pending = true;
                if (done != null)
                {
                    _pendingCallbacks.Add(done);
                }

                return;
            }

            StartWrite(reason, done != null ? new[] { done } : Array.Empty<Action<SaveResult>>());
        }

        /// <summary>A manual save outranks an automatic one when requests are coalesced (it shows "Game saved").</summary>
        private static int Priority(SaveReason reason) => reason == SaveReason.Autosave ? 0 : 1;

        /// <summary>Waits on the main thread for the running save (and any coalesced one) to finish (tests, quitting).</summary>
        public void CompleteNow()
        {
            while (_writing != null)
            {
                _writing.Wait();
                FinishWrite();
            }
        }

        private void StartWrite(SaveReason reason, IEnumerable<Action<SaveResult>> callbacks)
        {
            var session = Session;
            _writingReason = reason;
            _writingCallbacks.Clear();
            _writingCallbacks.AddRange(callbacks);
            if (session == null)
            {
                Complete(new SaveResult(reason, false, null, "There is no game to save."));
                return;
            }

            SaveSnapshot snapshot;
            SaveHeader header;
            try
            {
                snapshot = Snapshot(session);
                header = Header(session);
            }
            catch (Exception e)
            {
                Complete(new SaveResult(reason, false, null, e.Message));
                return;
            }

            var directory = Directory;
            var slug = session.Resort.Slug;
            var afterTemp = AfterTempWritten;
            var moveFrom = TakePendingMove(slug);
            _moveError = null;
            _writing = Task.Run(() =>
            {
                _moveError = MoveSave(directory, moveFrom, slug);
                return Write(directory, slug, header, snapshot, afterTemp);
            });
        }

        /// <summary>The whole snapshot: the session's state plus the map, snow and camera view (main thread).</summary>
        public SaveSnapshot Snapshot(GameSession session)
        {
            var snapshot = session.Capture();
            snapshot.Map = MapReference();
            var snow = SnowPresenter.Current;
            snapshot.Snow = new SnowSnapshot { NewSnowCm = snow != null && snow.Accumulator != null ? snow.NewSnowCm : 0f };
            if (_rig != null)
            {
                var view = _rig.TargetView;
                snapshot.View = new ViewSnapshot
                {
                    HasView = true,
                    Focus = new Vec2 { X = view.Focus.x, Y = view.Focus.y },
                    Heading = view.Heading,
                    Pitch = view.Pitch,
                    Distance = view.Distance,
                };
            }

            return snapshot;
        }

        /// <summary>The map this game is played on: its catalogue id (game-play-map-selection 2.3) and the CRC of its shipped heights.</summary>
        public MapRef MapReference()
        {
            var loader = _runner != null ? _runner.Loader : null;
            if (loader == null || loader.Map == null)
            {
                return new MapRef();
            }

            if (_heightsCrc == null)
            {
                var bytes = loader.Map.Heights != null ? loader.Map.Heights.bytes : Array.Empty<byte>();
                _heightsCrc = Crc32.Compute(bytes);
            }

            return new MapRef { Id = loader.MapId, HeightsCrc = _heightsCrc.Value };
        }

        private SaveHeader Header(GameSession session) => new SaveHeader
        {
            Name = session.Resort.Name,
            Slug = session.Resort.Slug,
            GameVersion = Application.version,
            SavedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
            GameTime = session.Clock.SimulatedSeconds,
            MapId = MapReference().Id,
            Mode = session.Mode.ToString(), // format 49 (game-play-new-game-setup design §6): for a save list
            ScenarioName = session.Setup.Scenario?.Name ?? "",
        };

        /// <summary>The worker: encode, write the temp file, flush, then swap it in. Returns the save's path.</summary>
        private static string Write(string directory, string slug, SaveHeader header, SaveSnapshot snapshot, Action<string> afterTemp)
        {
            var bytes = SaveFormat.Encode(header, snapshot, SaveFormat.PreferredCodec);
            System.IO.Directory.CreateDirectory(directory);
            var file = SavePaths.FileFor(directory, slug);
            var temp = SavePaths.TempFor(directory, slug);
            var backup = SavePaths.BackupFor(directory, slug);
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }

            afterTemp?.Invoke(temp);
            SwapIn(temp, file, backup);
            return file;
        }

        /// <summary>Puts the temp file in place, keeping the previous save as the backup.</summary>
        internal static void SwapIn(string temp, string file, string backup)
        {
            if (!File.Exists(file))
            {
                File.Move(temp, file);
                return;
            }

            try
            {
                File.Replace(temp, file, backup, true);
            }
            catch (Exception e) when (e is PlatformNotSupportedException || e is IOException)
            {
                // File systems without an atomic replace: copy the old save to the backup, then the new one over it.
                // The temp file stays until the copy succeeded, so a crash in between still leaves a whole file.
                File.Copy(file, backup, true);
                File.Copy(temp, file, true);
                File.Delete(temp);
            }
        }

        private void FinishWrite()
        {
            if (_writing == null || !_writing.IsCompleted)
            {
                return;
            }

            var task = _writing;
            _writing = null;
            ReportMoveError();
            SaveResult result;
            if (task.Status == TaskStatus.RanToCompletion)
            {
                WritesCompleted++;
                result = new SaveResult(_writingReason, true, task.Result, null);
            }
            else
            {
                var error = task.Exception?.GetBaseException();
                result = new SaveResult(_writingReason, false, null, Reason(error));
            }

            Complete(result);
        }

        private void Complete(SaveResult result)
        {
            LastResult = result;
            if (result.Succeeded)
            {
                RestartAutosave();
            }
            else
            {
                Debug.LogWarning("[Save] Saving failed: " + result.Error);
            }

            var callbacks = _writingCallbacks.ToArray();
            _writingCallbacks.Clear();
            foreach (var callback in callbacks)
            {
                callback(result);
            }

            SaveHub.RaiseCompleted(result);
            if (_pending)
            {
                _pending = false;
                var next = _pendingCallbacks.ToArray();
                _pendingCallbacks.Clear();
                StartWrite(_pendingReason, next);
            }
        }

        /// <summary>A short reason for the "Saving failed" notification.</summary>
        private static string Reason(Exception e) => e switch
        {
            null => "unknown error",
            UnauthorizedAccessException _ => "the save folder cannot be written to",
            DirectoryNotFoundException _ => "the save folder cannot be found",
            PathTooLongException _ => "the save path is too long",
            IOException io when io.Message.IndexOf("space", StringComparison.OrdinalIgnoreCase) >= 0 => "the disk is full",
            IOException _ => "the file could not be written (" + e.Message + ")",
            _ => e.Message,
        };
    }
}
