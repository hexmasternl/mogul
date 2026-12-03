using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Viewing
{
    /// <summary>
    /// The camera settings inspector (navigation design §12): the usual fields plus <b>Paste start view</b>, which
    /// reads a line copied with the read-out's Copy view, and <b>Use current view</b>, which takes the running game
    /// camera's view in Play mode.
    /// </summary>
    [CustomEditor(typeof(CameraSettingsAsset))]
    public sealed class CameraSettingsAssetEditor : UnityEditor.Editor
    {
        private string _message;
        private MessageType _messageType;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var settings = (CameraSettingsAsset)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Start view", EditorStyles.boldLabel);
            EditorGUILayout.SelectableLabel(CameraViewText.Format(settings.StartView), EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Paste start view"))
                {
                    var ok = PasteStartView(settings, GUIUtility.systemCopyBuffer, out var error);
                    _message = ok ? "Start view set from the clipboard." : "The clipboard does not hold a camera view: " + error;
                    _messageType = ok ? MessageType.Info : MessageType.Error;
                }

                using (new EditorGUI.DisabledScope(!Application.isPlaying || CameraControls.Current == null))
                {
                    if (GUILayout.Button(new GUIContent("Use current view", "In Play mode: the game camera's current view.")))
                    {
                        SetStartView(settings, CameraControls.Current.View);
                        _message = "Start view set from the game camera.";
                        _messageType = MessageType.Info;
                    }
                }
            }

            if (!string.IsNullOrEmpty(_message))
            {
                EditorGUILayout.HelpBox(_message, _messageType);
            }
        }

        /// <summary>Parses <paramref name="text"/> into the start view; on bad text the asset is left unchanged.</summary>
        public static bool PasteStartView(CameraSettingsAsset settings, string text, out string error)
        {
            if (!CameraViewText.TryParse(text, out var view, out error))
            {
                return false;
            }

            SetStartView(settings, view);
            return true;
        }

        private static void SetStartView(CameraSettingsAsset settings, CameraView view)
        {
            Undo.RecordObject(settings, "Set start view");
            settings.StartView = view;
            EditorUtility.SetDirty(settings);
        }
    }
}
