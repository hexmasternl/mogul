using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Mogul.Simulation.Saving
{
    /// <summary>The small, uncompressed part of a save that lists it (design §3).</summary>
    public sealed class SaveHeader
    {
        public string Name = "";
        public string Slug = "";
        public string GameVersion = "";
        public string SavedAtUtc = "";
        public double GameTime;
        public string MapId = "";

        /// <summary>The game's mode (format 49, game-play-new-game-setup design §6), for a save list; empty in older saves (Career).</summary>
        public string Mode = "";

        /// <summary>The scenario's name in a scenario game (format 49); empty otherwise.</summary>
        public string ScenarioName = "";

        /// <summary>Body compression: <see cref="SaveFormat.Brotli"/> or <see cref="SaveFormat.Deflate"/>.</summary>
        public string Codec = SaveFormat.Deflate;

        /// <summary>The format version read from the file (not written into the header JSON).</summary>
        [JsonIgnore]
        public int FormatVersion;

        public DateTime SavedAt => DateTime.TryParse(SavedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var t)
            ? t
            : DateTime.MinValue;
    }

    /// <summary>Why a save could not be read.</summary>
    public enum SaveReadIssue
    {
        None,
        Damaged,
        NewerVersion,
        WrongMap,
    }

    public sealed class SaveFormatException : Exception
    {
        public SaveFormatException(SaveReadIssue issue, string message) : base(message) => Issue = issue;

        public SaveReadIssue Issue { get; }
    }

    /// <summary>
    /// The save file layout (game-save-game design §3):
    /// <code>
    /// "MOGL" | version (uint16 LE) | header length H (uint32) | header JSON | body length B (uint32) | body CRC32 (uint32) | body
    /// </code>
    /// The body is the compressed UTF-8 JSON of <see cref="SaveSnapshot"/>, written with a fixed property order,
    /// invariant culture and round-trip floats, so encoding a decoded save gives the same bytes. Pure C#: no Unity I/O.
    /// </summary>
    public static class SaveFormat
    {
        /// <summary>
        /// 1: the first format. 2: adds <see cref="SaveSnapshot.ServiceBuildings"/>. 3: adds
        /// <see cref="SaveSnapshot.SkiGardens"/> and <see cref="SaveSnapshot.SkiSchools"/>. 4: adds
        /// <see cref="SaveSnapshot.Calendar"/> (game-hud-time-of-day). 5: adds pass prices and the running-cost accrual to
        /// <see cref="SaveSnapshot.Economy"/> (game-play-economy). 6: adds lift conditions, mechanics, maintenance bookkeeping
        /// and the "lift-breakdowns" random stream (game-play-lift-maintenance). 7: adds the resort reputation
        /// (game-resort-value). 8: adds build dates, hotels, venues and accommodation options (game-play-structure-details). 9: adds slope zones
        /// and slopes (game-play-slope-creator). 10: adds parking lots, hotel and venue positions and the visitor simulation
        /// (game-play-visitor-spawning). 11: adds the season opening to the visitors (game-play-resort-opening). 12: adds the
        /// player's open-to-public state and the last generation day (game-play-open-to-public). 13: adds each rider's lift and
        /// carrier and the visitors' motion clock, and drops the boarding credit (game-play-real-time-motion). 14: adds the lifts' wait
        /// statistics and each visitor's queue time (game-play-lift-queues). 15: adds research: the budget, projects, queue,
        /// inventions and spending (game-play-research-panel). 16: adds the progression: revealed areas, the daily skier record and the sent
        /// unlock notifications (game-play-area-unlocks). 17: adds the weather seed and the Top and Valley snow depths (game-play-weather).
        /// 18: adds the built retail buildings (game-play-ski-rental-and-shop). 19: adds the gondolas (game-play-gondola-lift). 20: adds the
        /// cable cars and the first-summit-lift flag (game-play-cable-car). 21: adds the chalets, guesthouses and hostels and each stay
        /// group's budget (game-play-chalets-guesthouses-hostels). 22: adds each lift's fitted upgrades and kept name and the lift
        /// works with a replacement's plan (game-play-lift-upgrades). 23: adds the lift certificates, inspection history and bookings and
        /// the inspection random stream (game-play-lift-inspections). 24: adds the finance records and the running-cost remainders per structure
        /// (game-play-finance-panel). 25: adds each visitor's patience, mood, latest thoughts and spending (game-play-visitor-inspect).
        /// 26: adds each visitor's skill points and lesson state, the lesson prices, today's sessions, figures and warning records,
        /// and the ski school income (game-play-ski-school-lessons). 27: adds the guest amenities (game-play-guest-amenities). 28: adds each
        /// visitor's day ratings and visit tally, the day ratings recorded since the last night and the guest reviews (game-play-guest-reviews).
        /// 29: adds the tenths of a game second the calendar carries between steps (game-play-game-speeds). 30: replaces research's active
        /// project and queue with the switched-on projects (game-play-research-parallel-projects; an older save's active and queued
        /// projects come back switched on when available, done on restore). 31: adds the milestone states and the daily visitor count
        /// (game-play-milestones; an older save loads with nothing completed and one evaluation after the restore). 32: adds the
        /// slope grooming records, groomer kinds and the night run (game-play-piste-grooming; an older save loads with grooming on,
        /// unknown build dates, every slope last groomed on the loaded date and standard groomers). 33: adds the lift-pass price period
        /// percentages, the season pass sale, the pass counts per type and the season-holder flag (game-play-lift-pass-types-periods; an
        /// older save loads with 100 % everywhere, no holders, no counts and this season's sale still to come). 34: adds the bank: loans,
        /// days below zero, the bankruptcy warning, the raised debt notifications and the collateral register (game-play-bank-loans; an
        /// older save loads with no loans, a count of 0, a normal status and collateral from the current price list). 35: adds roads, bus stops, shuttle lines with
        /// buses, riders and the passengers today, the cars and the parking lot sizes (game-play-parking-roads-shuttle; an older save
        /// loads with 40 × 25 m lots, a free road to each lot the rules allow, a warning for each lot that stays unconnected and a
        /// parked car for every day visitor group already there). 36: adds the main road, car models and colours, cars driving
        /// through, the turned-away count, the parking warning days and the legacy stub marker (game-play-main-road-cars; an older
        /// save loads with the main road, the stub kept where it is used and each car's model and colour drawn from its group). 37:
        /// adds each lot's type, the parking fee, the fee drive-ons today per lot and resort-wide, the "Parking too expensive"
        /// warning day and the turning-away car state (game-play-parking-lot-upgrade; an older lot gets its type from its size and
        /// an older save the default fee). 38: adds the statistics history (today so far, the day entries of the season year, the
        /// weeks and per-structure totals of up to 10 earlier season years; game-play-statistics-panel; an older save loads with
        /// empty history). 39: adds the build values, the slopes emptying for demolition and the next id of every structure list
        /// (game-play-demolish-move-structures; an older save loads with no build values, using the price-list fallback, and
        /// nothing emptying). 40: adds the venues' rotation, floor height, occupancy, income and party state and the visitors' venue
        /// plans (game-play-food-drink-catalogue-expansion; an older save loads with unrotated venues, no guests and no income).
        /// 41: adds the lifts emptying after closing (game-play-lift-opening-hours; an older save loads with
        /// none emptying and the lift hours decide whether each lift runs). 42: adds each slope's last night grooming result and the
        /// lanes of a shared slope in the night run (game-play-grooming-order; an older save loads with no result, except slopes
        /// missed for lack of a driver, which get "no driver", and every leg on its own). 43: adds each slope zone's host slope and
        /// distance along its run for junction zones (game-play-slope-merging; an older save loads with no junction zones).
        /// 44: adds the lifts closed by the player (game-play-close-lift; an older save loads with no lift closed). 45: adds the
        /// last grooming run report, the night run's candidate order and the slope and reason pairs notified for a first grooming
        /// failure (game-ui-grooming-run-report; an older save loads with no report and nothing notified). 46: adds the ski patrol (patrollers,
        /// open rescues, today's rescue and medical centre statistics, pending rescue penalties), the visitors' injuries and treatments,
        /// the injury counts and the injury random stream (game-play-ski-patrol-rescue; an older save loads with no patrol and no injuries).
        /// 47: adds each hotel's shape, sections per wing, rotation and floor altitude (game-play-hotel-build-tool; an older hotel loads
        /// Straight, rotated 0°, with the sections its rooms give split evenly, the extra one on the right, and its rooms kept).
        /// 48: adds the game's achievement state: eligibility and the season's breakdowns, loans repaid and ski-patrol treatments
        /// (game-play-achievements; an older save loads eligible with zero counts).
        /// 49: adds the game's setup: mode, difficulty preset, levels and resolved numbers, and a scenario's state; the header
        /// gains the mode and the scenario name (game-play-new-game-setup; an older save loads as Career, Normal).
        /// </summary>
        public const int Current = 49;
        public const string Brotli = "br";
        public const string Deflate = "deflate";

        private static readonly byte[] Magic = { (byte)'M', (byte)'O', (byte)'G', (byte)'L' };

        /// <summary>The codec new saves use: the smaller one this runtime offers (task 2.2).</summary>
        public static string PreferredCodec => IsBrotliAvailable ? Brotli : Deflate;

        /// <summary>
        /// Whether Brotli works here: the type must exist and a trial round trip must succeed, because a player's class
        /// library can carry <c>BrotliStream</c> without the native library behind it. Probed once.
        /// </summary>
        public static bool IsBrotliAvailable => BrotliWorks.Value;

        private static readonly Lazy<bool> BrotliWorks = new Lazy<bool>(() =>
        {
            try
            {
                if (BrotliType() == null)
                {
                    return false;
                }

                var sample = Encoding.UTF8.GetBytes("{\"probe\":\"Mogul Mogul Mogul\"}");
                var back = Decompress(Compress(sample, Brotli), Brotli);
                return back.Length == sample.Length && Encoding.UTF8.GetString(back) == Encoding.UTF8.GetString(sample);
            }
            catch (Exception)
            {
                return false; // DllNotFoundException, EntryPointNotFoundException, TypeInitializationException, …
            }
        });

        private static Type BrotliType() => Type.GetType("System.IO.Compression.BrotliStream, System.IO.Compression")
                                            ?? Type.GetType("System.IO.Compression.BrotliStream, System.IO.Compression.Brotli");

        public static JsonSerializerSettings Settings { get; } = new JsonSerializerSettings
        {
            Culture = CultureInfo.InvariantCulture,
            Formatting = Formatting.None,
            NullValueHandling = NullValueHandling.Include,
            DefaultValueHandling = DefaultValueHandling.Include,
            FloatFormatHandling = FloatFormatHandling.String,
            ContractResolver = new DefaultContractResolver(),
            Converters = { new RoundTripFloatConverter(), new PackedArrayConverter() },
        };

        public static string ToJson(SaveSnapshot snapshot) => JsonConvert.SerializeObject(snapshot, Settings);

        public static SaveSnapshot FromJson(string json) => JsonConvert.DeserializeObject<SaveSnapshot>(json, Settings);

        /// <summary>Encodes a whole save file.</summary>
        public static byte[] Encode(SaveHeader header, SaveSnapshot snapshot, string codec = null)
        {
            header.Codec = codec ?? header.Codec ?? PreferredCodec;
            var body = Compress(Encoding.UTF8.GetBytes(ToJson(snapshot)), header.Codec);
            var head = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(header, Settings));
            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                w.Write(Magic);
                w.Write((ushort)Current);
                w.Write((uint)head.Length);
                w.Write(head);
                w.Write((uint)body.Length);
                w.Write(Crc32.Compute(body));
                w.Write(body);
            }

            return stream.ToArray();
        }

        /// <summary>Reads only the header (a few hundred bytes); throws <see cref="SaveFormatException"/> on a bad file.</summary>
        public static SaveHeader ReadHeader(Stream stream)
        {
            using var r = new BinaryReader(stream, Encoding.UTF8, true);
            return ReadHeader(r);
        }

        public static SaveHeader ReadHeader(byte[] file)
        {
            using var stream = new MemoryStream(file, false);
            return ReadHeader(stream);
        }

        /// <summary>Decodes a whole file: header, CRC, body, migrations. Throws <see cref="SaveFormatException"/>.</summary>
        public static (SaveHeader Header, SaveSnapshot Snapshot) Decode(byte[] file)
        {
            using var stream = new MemoryStream(file, false);
            using var r = new BinaryReader(stream, Encoding.UTF8, true);
            var header = ReadHeader(r);
            if (header.FormatVersion > Current)
            {
                throw new SaveFormatException(SaveReadIssue.NewerVersion,
                    $"This save was made with a newer version of Mogul ({header.GameVersion}).");
            }

            if (header.FormatVersion < 1)
            {
                throw new SaveFormatException(SaveReadIssue.Damaged, "The save is damaged (no format version).");
            }

            try
            {
                var length = r.ReadUInt32();
                var crc = r.ReadUInt32();
                var body = r.ReadBytes((int)length);
                if (body.Length != length || Crc32.Compute(body) != crc)
                {
                    throw new SaveFormatException(SaveReadIssue.Damaged, "The save is damaged (checksum mismatch).");
                }

                var json = Encoding.UTF8.GetString(Decompress(body, header.Codec));
                var tree = JObject.Parse(json);
                tree = Migrations.Run(tree, header.FormatVersion);
                var snapshot = tree.ToObject<SaveSnapshot>(JsonSerializer.Create(Settings));
                return (header, snapshot);
            }
            catch (SaveFormatException)
            {
                throw;
            }
            catch (Exception e) when (!(e is SaveFormatException) && !(e is OutOfMemoryException))
            {
                throw new SaveFormatException(SaveReadIssue.Damaged, "The save is damaged: " + e.Message);
            }
        }

        private static SaveHeader ReadHeader(BinaryReader r)
        {
            try
            {
                var magic = r.ReadBytes(4);
                if (magic.Length != 4 || magic[0] != Magic[0] || magic[1] != Magic[1] || magic[2] != Magic[2] || magic[3] != Magic[3])
                {
                    throw new SaveFormatException(SaveReadIssue.Damaged, "Not a Mogul save.");
                }

                var version = r.ReadUInt16();
                var length = r.ReadUInt32();
                if (length > 1 << 20)
                {
                    throw new SaveFormatException(SaveReadIssue.Damaged, "The save header is damaged.");
                }

                var bytes = r.ReadBytes((int)length);
                var header = JsonConvert.DeserializeObject<SaveHeader>(Encoding.UTF8.GetString(bytes), Settings)
                             ?? throw new SaveFormatException(SaveReadIssue.Damaged, "The save header is empty.");
                header.FormatVersion = version;
                return header;
            }
            catch (SaveFormatException)
            {
                throw;
            }
            catch (Exception e) when (e is IOException || e is JsonException || e is EndOfStreamException || e is DecoderFallbackException)
            {
                throw new SaveFormatException(SaveReadIssue.Damaged, "The save header is damaged: " + e.Message);
            }
        }

        public static byte[] Compress(byte[] data, string codec)
        {
            using var output = new MemoryStream();
            using (var stream = CompressionStream(output, codec, CompressionMode.Compress))
            {
                stream.Write(data, 0, data.Length);
            }

            return output.ToArray();
        }

        public static byte[] Decompress(byte[] data, string codec)
        {
            using var input = new MemoryStream(data, false);
            using var stream = CompressionStream(input, codec, CompressionMode.Decompress);
            using var output = new MemoryStream();
            stream.CopyTo(output);
            return output.ToArray();
        }

        private static Stream CompressionStream(Stream inner, string codec, CompressionMode mode)
        {
            if (codec == Brotli)
            {
                var type = BrotliType()
                           ?? throw new SaveFormatException(SaveReadIssue.Damaged, "Brotli is not available on this platform.");
                return mode == CompressionMode.Compress
                    ? (Stream)Activator.CreateInstance(type, inner, CompressionLevel.Optimal, true)
                    : (Stream)Activator.CreateInstance(type, inner, CompressionMode.Decompress, true);
            }

            if (codec == Deflate)
            {
                return mode == CompressionMode.Compress
                    ? new DeflateStream(inner, CompressionLevel.Optimal, true)
                    : new DeflateStream(inner, CompressionMode.Decompress, true);
            }

            throw new SaveFormatException(SaveReadIssue.Damaged, $"Unknown save codec '{codec}'.");
        }
    }

    /// <summary>Floats and doubles as round-trip ("R") numbers in invariant culture, so re-encoding is byte-exact.</summary>
    public sealed class RoundTripFloatConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType) => objectType == typeof(float) || objectType == typeof(double);

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            var d = value is float f ? f : (double)value;
            var text = value is float g ? g.ToString("R", CultureInfo.InvariantCulture) : d.ToString("R", CultureInfo.InvariantCulture);
            if (double.IsNaN(d) || double.IsInfinity(d))
            {
                writer.WriteValue(text); // "NaN", "Infinity": strings, as JSON has no such numbers
            }
            else if (d == 0 && double.IsNegative(d))
            {
                writer.WriteValue("-0"); // as a number, every reader (Mono's double.Parse too) drops the sign
            }
            else
            {
                writer.WriteRawValue(text);
            }
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            var d = reader.Value switch
            {
                double v => v,
                long v => v,
                string s => s == "-0" ? -0.0 : double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture),
                _ => Convert.ToDouble(reader.Value, CultureInfo.InvariantCulture),
            };
            return objectType == typeof(float) ? (object)(float)d : d;
        }
    }

    /// <summary>
    /// Large numeric arrays as base64 of packed bytes inside the JSON (design §4): <c>int[]</c> as delta-encoded
    /// zig-zag varints (sorted index lists shrink to about a byte each), <c>short[]</c> as little-endian int16.
    /// <c>byte[]</c> is base64 already.
    /// </summary>
    public sealed class PackedArrayConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType) => objectType == typeof(int[]) || objectType == typeof(short[]);

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            using var stream = new MemoryStream();
            if (value is int[] ints)
            {
                var previous = 0;
                foreach (var v in ints)
                {
                    WriteVarint(stream, ZigZag(v - previous));
                    previous = v;
                }
            }
            else
            {
                foreach (var v in (short[])value)
                {
                    stream.WriteByte((byte)(v & 0xff));
                    stream.WriteByte((byte)((v >> 8) & 0xff));
                }
            }

            writer.WriteValue(Convert.ToBase64String(stream.ToArray()));
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            var bytes = Convert.FromBase64String((string)reader.Value ?? string.Empty);
            if (objectType == typeof(short[]))
            {
                if (bytes.Length % 2 != 0)
                {
                    throw new JsonSerializationException("A packed int16 array has an odd length.");
                }

                var shorts = new short[bytes.Length / 2];
                for (var i = 0; i < shorts.Length; i++)
                {
                    shorts[i] = (short)(bytes[2 * i] | (bytes[2 * i + 1] << 8));
                }

                return shorts;
            }

            var list = new System.Collections.Generic.List<int>();
            var pos = 0;
            var previous = 0;
            while (pos < bytes.Length)
            {
                previous += UnZigZag(ReadVarint(bytes, ref pos));
                list.Add(previous);
            }

            return list.ToArray();
        }

        private static uint ZigZag(int v) => (uint)((v << 1) ^ (v >> 31));

        private static int UnZigZag(uint v) => (int)(v >> 1) ^ -(int)(v & 1);

        private static void WriteVarint(Stream s, uint v)
        {
            while (v >= 0x80)
            {
                s.WriteByte((byte)(v | 0x80));
                v >>= 7;
            }

            s.WriteByte((byte)v);
        }

        private static uint ReadVarint(byte[] bytes, ref int pos)
        {
            uint result = 0;
            for (var shift = 0; shift < 35; shift += 7)
            {
                if (pos >= bytes.Length)
                {
                    throw new JsonSerializationException("A packed varint array ends early.");
                }

                var b = bytes[pos++];
                result |= (uint)(b & 0x7f) << shift;
                if ((b & 0x80) == 0)
                {
                    return result;
                }
            }

            throw new JsonSerializationException("A packed varint is too long.");
        }
    }

    /// <summary>CRC-32 (IEEE 802.3, the zlib polynomial).</summary>
    public static class Crc32
    {
        private static readonly uint[] Table = BuildTable();

        public static uint Compute(byte[] data) => Compute(data, 0, data.Length);

        public static uint Compute(byte[] data, int offset, int count)
        {
            var crc = 0xffffffffu;
            for (var i = offset; i < offset + count; i++)
            {
                crc = Table[(crc ^ data[i]) & 0xff] ^ (crc >> 8);
            }

            return ~crc;
        }

        private static uint[] BuildTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                var c = i;
                for (var k = 0; k < 8; k++)
                {
                    c = (c & 1) != 0 ? 0xedb88320u ^ (c >> 1) : c >> 1;
                }

                table[i] = c;
            }

            return table;
        }
    }

    /// <summary>
    /// Format upgrades (design §10): an ordered list of steps, step <c>i</c> turning a version <c>i + 1</c> body into
    /// version <c>i + 2</c>. Run in order on the decoded JSON before it becomes records.
    /// </summary>
    public static class Migrations
    {
        private static readonly Func<JObject, JObject>[] Steps = { V1ToV2, V2ToV3, V3ToV4, V4ToV5, V5ToV6, V6ToV7, V7ToV8, V8ToV9, V9ToV10, V10ToV11, V11ToV12, V12ToV13, V13ToV14, V14ToV15, V15ToV16, V16ToV17, V17ToV18, V18ToV19, V19ToV20, V20ToV21, V21ToV22, V22ToV23, V23ToV24, V24ToV25, V25ToV26, V26ToV27, V27ToV28, V28ToV29, V29ToV30, V30ToV31, V31ToV32, V32ToV33, V33ToV34, V34ToV35, V35ToV36, V36ToV37, V37ToV38, V38ToV39, V39ToV40, V40ToV41, V41ToV42, V42ToV43, V43ToV44, V44ToV45, V45ToV46, V46ToV47, V47ToV48, V48ToV49 };

        public static int Count => Steps.Length;

        public static JObject Run(JObject body, int fromVersion)
        {
            for (var v = fromVersion; v < SaveFormat.Current; v++)
            {
                body = Steps[v - 1](body);
            }

            return body;
        }

        /// <summary>Version 2 adds service buildings (game-play-build-service-buildings): a version-1 game has none.</summary>
        private static JObject V1ToV2(JObject body)
        {
            if (body["ServiceBuildings"] == null || body["ServiceBuildings"].Type == JTokenType.Null)
            {
                body["ServiceBuildings"] = new JArray();
            }

            return body;
        }

        /// <summary>Version 3 adds ski gardens and ski schools (assets-ski-school): an older game has none.</summary>
        private static JObject V2ToV3(JObject body)
        {
            foreach (var list in new[] { "SkiGardens", "SkiSchools" })
            {
                if (body[list] == null || body[list].Type == JTokenType.Null)
                {
                    body[list] = new JArray();
                }
            }

            return body;
        }

        /// <summary>
        /// Version 4 adds the game calendar (game-hud-time-of-day design §8): an older game resumes at the start of the
        /// season, Sunday 1 November 2026, 08:00.
        /// </summary>
        private static JObject V3ToV4(JObject body)
        {
            if (body["Calendar"] == null || body["Calendar"].Type == JTokenType.Null)
            {
                body["Calendar"] = new JObject { ["GameSeconds"] = Mogul.Simulation.Time.GameClockSettings.NewGameSeconds };
            }

            return body;
        }

        /// <summary>
        /// Version 5 adds lift pass prices and the running-cost accrual to the economy (game-play-economy design
        /// "Migration Plan"): an older game gets the default pass prices, nothing accrued, and its hour position taken
        /// from the calendar so bookings stay on the game clock's hours. The balance is unchanged.
        /// </summary>
        private static JObject V4ToV5(JObject body)
        {
            if (!(body["Economy"] is JObject economy))
            {
                economy = new JObject { ["BalanceTaler"] = 0L };
                body["Economy"] = economy;
            }

            if (!(economy["PassPrices"] is JObject prices) || prices.Count == 0)
            {
                prices = new JObject();
                foreach (var type in Mogul.Simulation.Economy.PassPrices.Types)
                {
                    prices[type.Id] = type.DefaultPriceTaler;
                }

                economy["PassPrices"] = prices;
            }

            if (economy["AccruedRunningCostTaler"] == null)
            {
                economy["AccruedRunningCostTaler"] = 0.0;
            }

            if (economy["SecondsIntoHour"] == null)
            {
                var seconds = body["Calendar"]?["GameSeconds"]?.Type == JTokenType.Integer
                    ? (long)body["Calendar"]["GameSeconds"]
                    : Mogul.Simulation.Time.GameClockSettings.NewGameSeconds;
                economy["SecondsIntoHour"] = ((seconds % 3600) + 3600) % 3600;
            }

            return body;
        }

        /// <summary>
        /// Version 6 adds lift maintenance (game-play-lift-maintenance design §8): an older game has every lift at 100%
        /// and Running (a lift saved as stopped keeps its stopped cable), no mechanics, and the breakdown stream starts
        /// from its fixed seed.
        /// </summary>
        private static JObject V5ToV6(JObject body)
        {
            foreach (var list in new[] { "LiftConditions", "Mechanics" })
            {
                if (body[list] == null || body[list].Type == JTokenType.Null)
                {
                    body[list] = new JArray();
                }
            }

            if (!(body["Maintenance"] is JObject))
            {
                body["Maintenance"] = new JObject
                {
                    ["NoMechanicsWarned"] = false, ["NextMechanicId"] = 1, ["LastWageDay"] = -1L, ["Minutes"] = 0L, ["SecondsIntoMinute"] = 0L,
                };
            }

            return body;
        }

        /// <summary>
        /// Version 7 adds the resort reputation (game-resort-value design §6): an older game starts at reputation 20
        /// with an empty trend and zeroed low-appeal counters.
        /// </summary>
        private static JObject V6ToV7(JObject body)
        {
            if (!(body["ResortValue"] is JObject))
            {
                body["ResortValue"] = new JObject { ["Reputation"] = 20.0, ["ReputationHistory"] = new JArray() }; // counters default to none (packed arrays are strings)
            }

            return body;
        }

        /// <summary>
        /// Version 8 adds build dates, hotels, venues and accommodation options (game-play-structure-details design §7):
        /// an older game has no build dates (every structure shows "Before records"), no hotels or venues and no options.
        /// The detachable lifts keep the target speed their drive already saved (the maximum, as nothing could change it).
        /// </summary>
        private static JObject V7ToV8(JObject body)
        {
            foreach (var key in new[] { "BuildDates", "Hotels", "Venues", "AccommodationOptions" })
            {
                if (!(body[key] is JArray))
                {
                    body[key] = new JArray();
                }
            }

            return body;
        }

        /// <summary>Version 9 adds slopes and slope zones (game-play-slope-creator design §9): an older game has none.</summary>
        private static JObject V8ToV9(JObject body)
        {
            foreach (var key in new[] { "SlopeZones", "Slopes" })
            {
                if (!(body[key] is JArray))
                {
                    body[key] = new JArray();
                }
            }

            return body;
        }

        /// <summary>Version 10 adds parking lots and visitors (game-play-visitor-spawning): an older game has none, and default prices.</summary>
        private static JObject V9ToV10(JObject body)
        {
            if (!(body["ParkingLots"] is JArray))
            {
                body["ParkingLots"] = new JArray();
            }

            if (!(body["Visitors"] is JObject))
            {
                body["Visitors"] = JObject.FromObject(new VisitorsSnapshot(), JsonSerializer.Create(SaveFormat.Settings));
            }

            return body;
        }

        /// <summary>
        /// Version 11 adds the season opening (game-play-resort-opening). An older game gets none: the visitor simulation
        /// works it out on its first step (open from the first Saturday of December when that has passed, or from the load
        /// day when the resort is ready; no announcement).
        /// </summary>
        private static JObject V10ToV11(JObject body)
        {
            if (body["Visitors"] is JObject visitors)
            {
                visitors.Remove("Opening");
            }

            return body;
        }

        /// <summary>
        /// Version 12 adds the player's open-to-public state and the last generation day (game-play-open-to-public design
        /// §6). A save with an opening record is open when the record says so. Without one (format 10 and older, or a
        /// format-11 save that had not worked it out yet) the old automatic rule decides: open from the first Saturday of
        /// December of its season and in January to April, with a late opening record (no announcement). The last
        /// generation day is the save's day when it is open and past 06:00, so loading never gives an extra run.
        /// </summary>
        private static JObject V11ToV12(JObject body)
        {
            if (!(body["Visitors"] is JObject visitors))
            {
                return body;
            }

            var seconds = body["Calendar"]?["GameSeconds"]?.Value<long>() ?? Mogul.Simulation.Time.GameClockSettings.NewGameSeconds;
            var date = Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(seconds).Date;
            var today = Mogul.Simulation.Visitors.VisitorSystem.DayOf(seconds);
            bool open;
            if (visitors["Opening"] is JObject opening)
            {
                open = opening["Open"]?.Value<bool>() ?? false;
            }
            else
            {
                var season = date.Month >= 11 ? date.Year : date.Year - 1;
                var fallback = new DateTime(season, 12, 1);
                while (fallback.DayOfWeek != DayOfWeek.Saturday)
                {
                    fallback = fallback.AddDays(1);
                }

                open = date.Month <= 4 || (date.Month >= 11 && date >= fallback);
                if (open)
                {
                    var openingDay = date > fallback ? today - (long)(date - fallback).TotalDays : today;
                    var guarantee = Mogul.Simulation.Visitors.VisitorTuning.CreateDefault().GuaranteeDays;
                    visitors["Opening"] = JObject.FromObject(new SeasonOpeningSnapshot
                    {
                        SeasonYear = season,
                        Open = true,
                        OpeningDay = openingDay,
                        GuaranteeDaysLeft = (int)Math.Max(0L, guarantee - (today - openingDay)),
                        Announced = true,
                    }, JsonSerializer.Create(SaveFormat.Settings));
                }
            }

            visitors["OpenToPublic"] = open;
            visitors["LastGeneratedDay"] = open && Mogul.Simulation.Visitors.VisitorSystem.HourOf(seconds) >= 6.0 ? today : -1L;
            return body;
        }

        /// <summary>
        /// Version 13 puts riders on carriers (game-play-real-time-motion design §4): an older save's riders have no
        /// carrier (−1), so the first step puts each on the nearest free carrier on the up side at or behind their place,
        /// else at the lift's top station. The boarding credit is gone; the motion clock starts at 0.
        /// </summary>
        private static JObject V12ToV13(JObject body)
        {
            if (!(body["Visitors"] is JObject visitors))
            {
                return body;
            }

            if (visitors["Visitors"] is JArray list)
            {
                foreach (var v in list)
                {
                    if (v is JObject o)
                    {
                        o["LiftId"] = -1;
                        o["Carrier"] = -1;
                    }
                }
            }

            if (visitors["Queues"] is JArray queues)
            {
                foreach (var q in queues)
                {
                    (q as JObject)?.Remove("BoardingCredit");
                }
            }

            visitors["MotionSeconds"] = 0.0;
            return body;
        }

        /// <summary>
        /// Version 14 adds the lifts' wait statistics (game-play-lift-queues design §7): an older save has none, so it
        /// loads with empty statistics, and its queued visitors count as having joined at load (their queue time is the
        /// saved motion clock).
        /// </summary>
        private static JObject V13ToV14(JObject body)
        {
            if (!(body["Visitors"] is JObject visitors))
            {
                return body;
            }

            var motion = visitors["MotionSeconds"]?.Value<double>() ?? 0.0;
            if (visitors["Visitors"] is JArray list)
            {
                foreach (var v in list)
                {
                    if (v is JObject o)
                    {
                        o["QueuedAt"] = motion;
                    }
                }
            }

            visitors.Remove("QueueStats");
            return body;
        }

        /// <summary>
        /// Version 15 adds research (game-play-research-panel design §9): an older save loads with the budget at None,
        /// no active or queued project, no points and nothing invented. Lifts it already has stay built (new builds need the
        /// inventions).
        /// </summary>
        private static JObject V14ToV15(JObject body)
        {
            // The research tree (game-research-tree design §8) shares this step: research is marked as missing (null),
            // so the restore counts every node whose items the save already built as invented.
            body["Research"] = JValue.CreateNull();
            return body;
        }

        /// <summary>
        /// Version 16 adds the progression (game-play-area-unlocks design §9): an older save loads with only the start area
        /// revealed, a best daily skier count of 0, an empty day and no unlock notification sent.
        /// </summary>
        private static JObject V15ToV16(JObject body)
        {
            body["Progression"] = JValue.CreateNull();
            return body;
        }

        /// <summary>
        /// Version 17 adds the weather (game-play-weather design §9): an older save gets the fixed seed 0x77656174 ("weat")
        /// and the starting depths 114 cm at the Top and 64 cm in the Valley, so it always gets the same weather.
        /// </summary>
        private static JObject V16ToV17(JObject body)
        {
            body["Weather"] = new JObject
            {
                ["Seed"] = Mogul.Simulation.Weather.WeatherService.LegacySeed,
                ["TopCm"] = Mogul.Simulation.Weather.SnowDepths.StartTopCm,
                ["ValleyCm"] = Mogul.Simulation.Weather.SnowDepths.StartValleyCm,
            };
            return body;
        }

        /// <summary>Version 18 adds the retail buildings (game-play-ski-rental-and-shop): an older save has none.</summary>
        private static JObject V17ToV18(JObject body)
        {
            body["Retail"] = new JArray();
            return body;
        }

        /// <summary>Version 19 adds the gondolas (game-play-gondola-lift): an older save has none.</summary>
        private static JObject V18ToV19(JObject body)
        {
            body["GondolaLifts"] = new JArray();
            return body;
        }

        /// <summary>Version 20 adds the cable cars (game-play-cable-car): an older save has none and no summit lift yet.</summary>
        private static JObject V19ToV20(JObject body)
        {
            body["CableCars"] = new JArray();
            return body;
        }

        /// <summary>
        /// Version 21 adds lodging (game-play-chalets-guesthouses-hostels): an older save has none. Its stay groups have no
        /// budget; the session gives them one from their home's mix and group id after loading.
        /// </summary>
        private static JObject V20ToV21(JObject body)
        {
            body["Lodging"] = new JArray();
            return body;
        }

        /// <summary>
        /// Version 22 adds lift upgrades and works (game-play-lift-upgrades design §7): an older save has no upgrades and
        /// no works, except that a detachable that had covers gets Weather covers fitted.
        /// </summary>
        private static JObject V21ToV22(JObject body)
        {
            var upgrades = new JArray();
            if (body["DetachableLifts"] is JArray detachables)
            {
                foreach (var lift in detachables.OfType<JObject>())
                {
                    if (lift["HasCovers"]?.Type == JTokenType.Boolean && (bool)lift["HasCovers"])
                    {
                        upgrades.Add(new JObject
                        {
                            ["LiftId"] = lift["Id"],
                            ["UpgradeIds"] = new JArray(Mogul.Simulation.Lifts.LiftUpgradeCatalogue.WeatherCoversId),
                        });
                    }
                }
            }

            body["LiftUpgrades"] = upgrades;
            body["LiftWorks"] = new JArray();
            return body;
        }

        /// <summary>
        /// Version 23 adds the lift certificates (game-play-lift-inspections design §9): an older save has no certificates,
        /// bookings or history; on load every built lift is certified until the 31 October that ends the season year of the
        /// save's date, so a save made in October still gets its yearly inspections if their day has not passed.
        /// </summary>
        private static JObject V22ToV23(JObject body)
        {
            body["Inspections"] = new JObject { ["Certificates"] = new JArray(), ["ReminderYear"] = 0 };
            return body;
        }

        /// <summary>
        /// Version 24 adds the finance records (game-play-finance-panel design §6): an older save has none, so it loads with
        /// empty records on the save's season year (the chart starts at load) and its single running-cost remainder as a
        /// resort-wide part. Nothing in the data changes; the missing <c>Finance</c> record is the marker.
        /// </summary>
        private static JObject V23ToV24(JObject body) => body;

        /// <summary>
        /// Version 25 adds each visitor's patience, mood, thoughts and spending (game-play-visitor-inspect design §8). Nothing in the
        /// data changes: a visitor without them (patience and mood −1) gets a patience drawn from its id, the start mood for its kind,
        /// no thoughts and no spending on load, deterministically.
        /// </summary>
        private static JObject V24ToV25(JObject body) => body;

        /// <summary>
        /// Version 26 adds lessons (game-play-ski-school-lessons design §9). Nothing in the data changes: a save without them loads
        /// with the default prices, no sessions and no ski school income; each visitor gets the middle of their level's band as
        /// skill points (10, 30, 52, 75 or 92) and a lesson type drawn from their seed and group budget, deterministically.
        /// </summary>
        private static JObject V25ToV26(JObject body) => body;

        /// <summary>
        /// Version 27 adds the guest amenities (game-play-guest-amenities design §9). Nothing in the data changes: a save without them
        /// loads with no amenities, no pass or toilet lines, the default locker price and full comfort; every visitor already in the
        /// resort paid on arrival, so their passes cover their stay (the day for a day visitor) and nobody goes to a sales point for
        /// days already paid.
        /// </summary>
        private static JObject V26ToV27(JObject body) => body;

        /// <summary>
        /// Version 28 adds the guest reviews (game-play-guest-reviews design §6). Nothing in the data changes: a save without them loads
        /// with an empty review feed, no day ratings recorded since the last night, and every visitor without day ratings and with an
        /// empty visit tally.
        /// </summary>
        private static JObject V27ToV28(JObject body) => body;

        /// <summary>
        /// Version 29 adds the fraction of a game second the calendar carries between steps (game-play-game-speeds design §2).
        /// Nothing in the data changes: a save without it loads with no carried fraction.
        /// </summary>
        private static JObject V28ToV29(JObject body) => body;

        /// <summary>
        /// Version 30 saves the switched-on research projects (game-play-research-parallel-projects design §5). The older
        /// Active and Queue fields are kept in the body and turned into switched-on projects on restore.
        /// </summary>
        private static JObject V29ToV30(JObject body) => body;

        /// <summary>
        /// Version 31 saves the milestones (game-play-milestones design §7). A save without them loads with an empty
        /// Milestones record: nothing completed, and the evaluation after the restore completes what is already met.
        /// </summary>
        private static JObject V30ToV31(JObject body)
        {
            body["Milestones"] ??= new JObject();
            return body;
        }

        /// <summary>
        /// Version 32 saves piste grooming (game-play-piste-grooming design §8). An older save has no Grooming record; the
        /// restore then turns grooming on for every slope with an unknown build date, last groomed on the loaded date.
        /// </summary>
        private static JObject V31ToV32(JObject body) => body;

        /// <summary>
        /// Version 33 saves the lift-pass price period percentages, the season pass sale, the pass counts per type and each
        /// visitor's season-holder flag (game-play-lift-pass-types-periods design §7). An older save has none of them and
        /// loads with 100 % in every period, the default season pass price, no holders, no counts and this season's sale
        /// still to come; every new field defaults to that, so the step changes nothing.
        /// </summary>
        private static JObject V32ToV33(JObject body) => body;

        /// <summary>
        /// Version 34 saves the bank (game-play-bank-loans design §7). An older save has none: the restore then starts it
        /// with no loans, a count of 0 and a normal status, and fills the collateral register from the standing structures
        /// at their current price-list quote (no clearing) and the land price of the bought areas, so the step changes nothing.
        /// </summary>
        private static JObject V33ToV34(JObject body) => body;

        /// <summary>
        /// Version 35 saves the infrastructure (roads, stops, lines, buses, cars) and each lot's size (game-play-parking-roads-shuttle
        /// task 7.1). An older save has none: the restore lays the valley road, gives lots 40 × 25 m, connects them by free roads
        /// where it can and parks a car for each day visitor group (task 7.2), so the step changes nothing.
        /// </summary>
        private static JObject V34ToV35(JObject body) => body;

        /// <summary>
        /// Version 36 saves each car's model, colour, entry and exit end and the driving-through state, the day visitors
        /// turned away today, the days the parking warnings were last raised and whether the old valley stub stays
        /// (game-play-main-road-cars task 5.1). An older save has none: the restore lays the main road, keeps the stub only
        /// where a player road or lot uses it, and gives each car the model and colour drawn from its group, so the step
        /// changes nothing.
        /// </summary>
        private static JObject V35ToV36(JObject body) => body;

        /// <summary>
        /// Version 37 saves each lot's type, the parking fee, the fee drive-ons today, the "Parking too expensive" warning day
        /// and the turning-away car state (game-play-parking-lot-upgrade task 6.1). An older save has none: the restore gives
        /// each lot the type its size fits (Large parking lot when a side is over 60 m) and the default fee, so the step
        /// changes nothing.
        /// </summary>
        private static JObject V36ToV37(JObject body) => body;

        /// <summary>
        /// Version 38 saves the statistics history (game-play-statistics-panel task 3.1). An older save has none: the restore
        /// gives empty history with today starting at the load moment, so the step changes nothing.
        /// </summary>
        private static JObject V37ToV38(JObject body) => body;

        /// <summary>
        /// Version 39 saves the build values, the slopes emptying for demolition and the next ids (game-play-demolish-move-structures
        /// task 8.1). An older save has none: no build values (the price-list fallback), nothing emptying and the next ids worked
        /// out from the saved ids, so the step changes nothing.
        /// </summary>
        private static JObject V38ToV39(JObject body) => body;

        /// <summary>
        /// Version 40 saves each venue's rotation and floor height, its occupancy and income, the party state of the
        /// slopeside venues and the visitors' venue plans (game-play-food-drink-catalogue-expansion task 3.1). An older save
        /// has none: its venues load where they were, unrotated, with no guests and no income, so the step changes nothing.
        /// </summary>
        private static JObject V39ToV40(JObject body) => body;

        /// <summary>
        /// Version 41 saves the lifts emptying after closing (game-play-lift-opening-hours task 2.4). An older save has none: on
        /// load every lift follows the lift hours, so the step changes nothing.
        /// </summary>
        private static JObject V40ToV41(JObject body) => body;

        /// <summary>
        /// Version 42 saves each slope's last night grooming result and the lanes of a shared slope (game-play-grooming-order
        /// task 6.1). Missing fields load as defaults: no result (or NoDriver from the old missed flag) and lane 0 of 1, done
        /// on restore, so the step changes nothing.
        /// </summary>
        private static JObject V41ToV42(JObject body) => body;

        /// <summary>
        /// Version 43 saves the host slope and distance of every junction zone (game-play-slope-merging task 3.3). A missing
        /// host loads as 0, an ordinary zone, so the step changes nothing.
        /// </summary>
        private static JObject V42ToV43(JObject body) => body;

        /// <summary>
        /// Version 44 saves the lifts closed by the player (game-play-close-lift task 3.1). A missing list loads as no lift
        /// closed, done on restore, so the step changes nothing.
        /// </summary>
        private static JObject V43ToV44(JObject body) => body;

        /// <summary>
        /// Version 45 saves the last grooming run report, the night run's candidate order and the notified first-failure
        /// pairs (game-ui-grooming-run-report task 5.1). Missing fields load as no report, no candidates (a run in progress
        /// then closes without a report) and nothing notified, done on restore, so the step changes nothing.
        /// </summary>
        private static JObject V44ToV45(JObject body) => body;

        /// <summary>Version 46 adds the ski patrol and the visitors' injuries (game-play-ski-patrol-rescue): an older game has neither.</summary>
        private static JObject V45ToV46(JObject body) => body;

        /// <summary>
        /// Version 47 adds the hotel layout and rotation (game-play-hotel-build-tool design D6): a hotel record without a shape
        /// gets the layout derived from its rooms on restore, so the step changes nothing.
        /// </summary>
        private static JObject V46ToV47(JObject body) => body;

        /// <summary>
        /// Version 48 adds the game's achievement state (game-play-achievements design §6): a game saved before it is eligible,
        /// with no breakdowns this season, no loans repaid and no ski-patrol treatments counted.
        /// </summary>
        private static JObject V47ToV48(JObject body)
        {
            if (body["Achievements"] == null || body["Achievements"].Type == JTokenType.Null)
            {
                body["Achievements"] = new JObject { ["Enabled"] = true };
            }

            return body;
        }

        /// <summary>
        /// Version 49 adds the game's setup (game-play-new-game-setup design §6): a game saved before it is a Career game on
        /// Normal difficulty, every value at its Normal level and every number the identity.
        /// </summary>
        private static JObject V48ToV49(JObject body)
        {
            if (body["Setup"] == null || body["Setup"].Type == JTokenType.Null)
            {
                var levels = new JArray();
                foreach (var _ in Mogul.Simulation.Setup.DifficultyValues.Settings)
                {
                    levels.Add(nameof(Mogul.Simulation.Setup.DifficultyLevel.Normal));
                }

                body["Setup"] = new JObject
                {
                    ["Mode"] = nameof(Mogul.Simulation.Setup.GameMode.Career),
                    ["Preset"] = nameof(Mogul.Simulation.Setup.DifficultyPreset.Normal),
                    ["Levels"] = levels,
                    ["StartingMoney"] = 1.0,
                    ["ConstructionPrices"] = 1.0,
                    ["VisitorDemand"] = 1.0,
                    ["WeatherPrecipitationFactor"] = 1.0,
                    ["WeatherTemperatureOffset"] = 0.0,
                    ["WeatherWindFactor"] = 1.0,
                    ["BreakdownRate"] = 1.0,
                };
            }

            return body;
        }
    }
}
