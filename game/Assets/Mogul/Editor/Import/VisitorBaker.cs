using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Staff;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mogul.Editor.Import
{
    /// <summary>
    /// Bakes the visitor clips (VisitorClips.fbx, both rigs) into <c>VisitorBones.asset</c> and builds
    /// <c>VisitorCharacterSet.asset</c> (assets-visitor-characters task 4.2, design §3, §4, §7). Every clip is sampled
    /// per frame at 30 fps on an instance of the clips model; the skin transform of each bone is
    /// <c>bone.localToWorld × bindpose</c> (body bones use the proportion's own bind pose, the gear bones always the
    /// male one, since the gear is modelled at male rest). Run from the command line with
    /// <c>-executeMethod Mogul.Editor.Import.VisitorBaker.Bake</c>, from the menu, or from tests.
    /// </summary>
    public static class VisitorBaker
    {
        public const string BonesPath = ModelImport.VisitorsFolder + "VisitorBones.asset";
        public const string CharacterSetPath = ModelImport.VisitorsFolder + "VisitorCharacterSet.asset";

        public static readonly string[] GearNames = { "Skis_OnFeet", "Skis_Carried", "Poles_InHands", "Board_OnFeet", "Board_Carried" };

        private static readonly string[] Skis = { "Skis_OnFeet", "Poles_InHands" };
        private static readonly string[] Board = { "Board_OnFeet" };

        /// <summary>Mirror of the <c>CLIPS</c> table in art/blender/characters/visitors/animate_visitors.py: name, frames, gear. All loop.</summary>
        public static readonly (string Name, int Frames, bool Loop, string[] Gear)[] Clips =
        {
            ("Stand_Hold_Ski", 60, true, new[] { "Skis_Carried" }),
            ("Stand_Hold_Board", 60, true, new[] { "Board_Carried" }),
            ("Walk_Carry_Ski", 30, true, new[] { "Skis_Carried" }),
            ("Walk_Carry_Board", 30, true, new[] { "Board_Carried" }),
            ("Rest_Stand", 60, true, Array.Empty<string>()),
            ("Rest_Sit", 60, true, Array.Empty<string>()),
            ("Ready_Ski", 60, true, Skis),
            ("Ready_Board", 60, true, Board),
            ("Ride_Button_Ski", 60, true, Skis),
            ("Ride_Button_Board", 60, true, Board),
            ("Ride_TBar_Ski", 60, true, Skis),
            ("Ride_TBar_Board", 60, true, Board),
            ("Ride_Chair_Ski", 60, true, Skis),
            ("Ride_Chair_Board", 60, true, Board),
            ("Run_Straight_Ski", 60, true, Skis),
            ("Run_Left_Ski", 60, true, Skis),
            ("Run_Right_Ski", 60, true, Skis),
            ("Run_Straight_Board", 60, true, Board),
            ("Run_Left_Board", 60, true, Board),
            ("Run_Right_Board", 60, true, Board),
            ("Party_Dance", 60, true, Array.Empty<string>()), // game-play-food-drink-catalogue-expansion 6.3
            ("Party_Drink", 60, true, Array.Empty<string>()),
        };

        private static readonly VisitorSex[] Proportions = { VisitorSex.Female, VisitorSex.Male };

        // Test points (mesh space, metres) for measuring the half-precision encoding error.
        private static readonly Vector3[] ProbePoints =
        {
            new(-1, -1, -1), new(1, -1, -1), new(-1, 1, -1), new(1, 1, -1),
            new(-1, -1, 2), new(1, -1, 2), new(-1, 1, 2), new(1, 1, 2), new(0, 2, 0), new(0, 0, 2),
        };

        [MenuItem("Mogul/Content/Bake Visitor Characters")]
        public static void Bake()
        {
            // The visitor catalogue first (its order is the renderer's character index), then the staff figures (game-art-detail-staff-uniforms 2.1).
            var characters = VisitorCharacterCatalogue.All.Concat(StaffCharacters.All).ToList();
            var models = characters.ToDictionary(c => c.Id, c => Load<GameObject>(ModelImport.VisitorModelPath(c.Id)));
            var gearModel = Load<GameObject>(ModelImport.VisitorGearPath);

            var firstRenderer = Lod(models[characters[0].Id], 0);
            var boneNames = firstRenderer.bones.Select(b => b.name).ToArray();
            var gearRenderers = gearModel.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var gearBones = GearBones(gearRenderers);

            var bindposes = new Dictionary<VisitorSex, Matrix4x4[]>();
            foreach (var sex in Proportions)
            {
                var character = characters.First(c => c.Sex == sex);
                var poses = CanonicalBindposes(Lod(models[character.Id], 0), boneNames);
                foreach (var gr in gearRenderers)
                {
                    var gearPoses = CanonicalBindposes(gr, boneNames, onlyPresent: true);
                    foreach (var b in gearBones)
                    {
                        if (gearPoses[b] != default)
                        {
                            poses[b] = gearPoses[b];
                        }
                    }
                }

                bindposes[sex] = poses;
            }

            var (texture, table, error) = BakeTexture(boneNames, bindposes);

            var bones = LoadOrCreate<VisitorBones>(BonesPath);
            ReplaceSubAssets<Texture2D>(bones, new Object[] { texture });
            bones.Set(texture, boneNames, table, error);
            EditorUtility.SetDirty(bones);

            var set = LoadOrCreate<VisitorCharacterSet>(CharacterSetPath);
            var remapped = new List<Object>();
            var entries = characters.Select(c => new VisitorCharacterMeshes
            {
                Id = c.Id,
                Sex = c.Sex,
                Sport = c.Sport,
                Lods = Enumerable.Range(0, VisitorCharacterSet.LodCount).Select(l => Canonical(Lod(models[c.Id], l), boneNames, remapped)).ToArray(),
            }).ToArray();
            var gear = GearNames.Select(g => new VisitorGearMeshes
            {
                Name = g,
                Lods = Enumerable.Range(0, VisitorCharacterSet.LodCount)
                    .Select(l => Canonical(gearRenderers.Single(r => r.name == $"{g}_LOD{l}"), boneNames, remapped))
                    .ToArray(),
            }).ToArray();
            ReplaceSubAssets<Mesh>(set, remapped.ToArray());
            set.Set(bones, entries, gear);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"VisitorBaker: {table.Length} clips, {texture.width}x{texture.height} RGBAHalf ({texture.GetRawTextureData<byte>().Length} bytes), " +
                      $"max encoding error {error * 1000f:F2} mm, {remapped.Count} remapped meshes, gear bones {string.Join(",", gearBones.Select(b => boneNames[b]))}.");
        }

        private static (Texture2D Texture, VisitorBoneClip[] Table, float Error) BakeTexture(string[] boneNames, Dictionary<VisitorSex, Matrix4x4[]> bindposes)
        {
            var clipAssets = AssetDatabase.LoadAllAssetsAtPath(ModelImport.VisitorClipsPath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .ToDictionary(c => c.name.Substring(c.name.IndexOf('|') + 1));
            var rows = Proportions.Length * Clips.Sum(c => c.Frames);
            var width = boneNames.Length * VisitorBones.TexelsPerBone;
            var data = new ushort[rows * width * 4];
            var table = new List<VisitorBoneClip>();
            var error = 0f;

            var instance = Object.Instantiate(Load<GameObject>(ModelImport.VisitorClipsPath));
            try
            {
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                instance.transform.localScale = Vector3.one;
                var row = 0;
                foreach (var sex in Proportions)
                {
                    var rig = instance.GetComponentsInChildren<Transform>(true).Single(t => t.name == "VisitorRig_" + sex);
                    var rigBones = rig.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                    var bones = boneNames.Select(n => rigBones.TryGetValue(n, out var t) ? t : throw new InvalidOperationException($"Bone {n} missing on {rig.name}")).ToArray();
                    var toCharacter = Matrix4x4.Translate(-rig.position);
                    var prefix = sex == VisitorSex.Female ? "F_" : "M_";
                    foreach (var (name, frames, loop, gear) in Clips)
                    {
                        if (!clipAssets.TryGetValue(prefix + name, out var clip))
                        {
                            throw new InvalidOperationException($"Clip {prefix}{name} missing in {ModelImport.VisitorClipsPath}");
                        }

                        table.Add(new VisitorBoneClip { Name = name, Proportion = sex, StartRow = row, FrameCount = frames, Loop = loop, Gear = gear.ToArray() });
                        var previous = new Quaternion[bones.Length];
                        for (var f = 0; f < frames; f++, row++)
                        {
                            clip.SampleAnimation(instance, f / (float)VisitorBones.FramesPerSecond);
                            for (var b = 0; b < bones.Length; b++)
                            {
                                var skin = toCharacter * bones[b].localToWorldMatrix * bindposes[sex][b];
                                var (q, t, s) = Decompose(skin);
                                if (f > 0 && Quaternion.Dot(q, previous[b]) < 0f)
                                {
                                    q = new Quaternion(-q.x, -q.y, -q.z, -q.w); // keep neighbouring frames in one hemisphere for blending
                                }

                                previous[b] = q;
                                var i = (row * width + b * VisitorBones.TexelsPerBone) * 4;
                                var values = new[] { q.x, q.y, q.z, q.w, t.x, t.y, t.z, s };
                                for (var k = 0; k < 8; k++)
                                {
                                    data[i + k] = Mathf.FloatToHalf(values[k]);
                                }

                                var decoded = Matrix4x4.TRS(
                                    new Vector3(Mathf.HalfToFloat(data[i + 4]), Mathf.HalfToFloat(data[i + 5]), Mathf.HalfToFloat(data[i + 6])),
                                    new Quaternion(Mathf.HalfToFloat(data[i]), Mathf.HalfToFloat(data[i + 1]), Mathf.HalfToFloat(data[i + 2]), Mathf.HalfToFloat(data[i + 3])).normalized,
                                    Vector3.one * Mathf.HalfToFloat(data[i + 7]));
                                foreach (var p in ProbePoints)
                                {
                                    error = Mathf.Max(error, Vector3.Distance(skin.MultiplyPoint3x4(p), decoded.MultiplyPoint3x4(p)));
                                }
                            }
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }

            var texture = new Texture2D(width, rows, TextureFormat.RGBAHalf, false, true)
            {
                name = "VisitorBoneTexture",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0,
            };
            texture.SetPixelData(data, 0);
            texture.Apply(false, false);
            return (texture, table.ToArray(), error);
        }

        private static (Quaternion Rotation, Vector3 Translation, float Scale) Decompose(Matrix4x4 m)
        {
            var det = m.m00 * (m.m11 * m.m22 - m.m12 * m.m21) - m.m01 * (m.m10 * m.m22 - m.m12 * m.m20) + m.m02 * (m.m10 * m.m21 - m.m11 * m.m20);
            var s = Mathf.Sign(det) * Mathf.Pow(Mathf.Abs(det), 1f / 3f);
            var r = Matrix4x4.identity;
            r.SetColumn(0, m.GetColumn(0) / s);
            r.SetColumn(1, m.GetColumn(1) / s);
            r.SetColumn(2, m.GetColumn(2) / s);
            var q = Quaternion.LookRotation(r.GetColumn(2), r.GetColumn(1)).normalized;
            return (q, m.GetColumn(3), s);
        }

        private static List<int> GearBones(IEnumerable<SkinnedMeshRenderer> gearRenderers)
        {
            var names = new HashSet<string>();
            foreach (var r in gearRenderers)
            {
                foreach (var w in r.sharedMesh.boneWeights)
                {
                    if (w.weight0 > 0f) names.Add(r.bones[w.boneIndex0].name);
                    if (w.weight1 > 0f) names.Add(r.bones[w.boneIndex1].name);
                    if (w.weight2 > 0f) names.Add(r.bones[w.boneIndex2].name);
                    if (w.weight3 > 0f) names.Add(r.bones[w.boneIndex3].name);
                }
            }

            var canonical = Lod(Load<GameObject>(ModelImport.VisitorModelPath(VisitorCharacterCatalogue.All[0].Id)), 0).bones.Select(b => b.name).ToList();
            return names.Select(n => canonical.IndexOf(n)).Where(i => i >= 0).OrderBy(i => i).ToList();
        }

        private static Matrix4x4[] CanonicalBindposes(SkinnedMeshRenderer renderer, string[] boneNames, bool onlyPresent = false)
        {
            var own = renderer.bones.Select(b => b.name).ToList();
            var poses = renderer.sharedMesh.bindposes;
            return boneNames.Select(n =>
            {
                var i = own.IndexOf(n);
                return i >= 0 ? poses[i] : onlyPresent ? default : throw new InvalidOperationException($"Bone {n} missing on {renderer.name}");
            }).ToArray();
        }

        /// <summary>The renderer's mesh if its bones are in the canonical order, otherwise a copy with remapped weights.</summary>
        private static Mesh Canonical(SkinnedMeshRenderer renderer, string[] boneNames, List<Object> remapped)
        {
            var own = renderer.bones.Select(b => b.name).ToArray();
            if (own.SequenceEqual(boneNames))
            {
                return renderer.sharedMesh;
            }

            var map = own.Select(n => Array.IndexOf(boneNames, n)).ToArray();
            if (map.Any(i => i < 0))
            {
                throw new InvalidOperationException($"{renderer.name} has bones outside the rig");
            }

            var mesh = Object.Instantiate(renderer.sharedMesh);
            mesh.name = renderer.sharedMesh.name;
            mesh.boneWeights = renderer.sharedMesh.boneWeights.Select(w => new BoneWeight
            {
                boneIndex0 = map[w.boneIndex0], weight0 = w.weight0,
                boneIndex1 = map[w.boneIndex1], weight1 = w.weight1,
                boneIndex2 = map[w.boneIndex2], weight2 = w.weight2,
                boneIndex3 = map[w.boneIndex3], weight3 = w.weight3,
            }).ToArray();
            var poses = Enumerable.Repeat(Matrix4x4.identity, boneNames.Length).ToArray();
            var source = renderer.sharedMesh.bindposes;
            for (var i = 0; i < map.Length; i++)
            {
                poses[map[i]] = source[i];
            }

            mesh.bindposes = poses;
            remapped.Add(mesh);
            return mesh;
        }

        private static SkinnedMeshRenderer Lod(GameObject model, int lod) =>
            model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name.EndsWith($"_LOD{lod}"));

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Missing {path}");

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static void ReplaceSubAssets<T>(Object main, Object[] replacements) where T : Object
        {
            var path = AssetDatabase.GetAssetPath(main);
            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(path).OfType<T>().Where(o => o != main).ToArray())
            {
                AssetDatabase.RemoveObjectFromAsset(old);
                Object.DestroyImmediate(old, true);
            }

            foreach (var o in replacements)
            {
                AssetDatabase.AddObjectToAsset(o, main);
            }
        }
    }
}
