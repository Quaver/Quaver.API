using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using Force.DeepCloner;
using Quaver.API.Enums;
using Quaver.API.Maps;
using Quaver.API.Maps.Structures;
using Xunit;
using YamlDotNet.Serialization;

namespace Quaver.API.Tests.Quaver
{
    public class TestCaseQua
    {
        private const string LN_CONVERSION_INPUT = "./Quaver/Resources/ln-conversion-input.qua";

        [Fact]
        public void MirrorHitObjects4K()
        {
            var qua = new Qua { Mode = GameMode.Keys4 };

            for (var i = 0; i < qua.GetKeyCount(); i++)
                qua.HitObjects.Add(new HitObjectInfo { Lane = i + 1 });

            qua.MirrorHitObjects();

            Assert.True(qua.HitObjects[0].Lane == 4 &&
                        qua.HitObjects[1].Lane == 3 &&
                        qua.HitObjects[2].Lane == 2 &&
                        qua.HitObjects[3].Lane == 1);
        }

        [Fact]
        public void MirrorHitObjects7K()
        {
            var qua = new Qua { Mode = GameMode.Keys7 };

            for (var i = 0; i < qua.GetKeyCount(); i++)
                qua.HitObjects.Add(new HitObjectInfo { Lane = i + 1 });

            qua.MirrorHitObjects();

            Assert.True(qua.HitObjects[0].Lane == 7 &&
                        qua.HitObjects[1].Lane == 6 &&
                        qua.HitObjects[2].Lane == 5 &&
                        qua.HitObjects[3].Lane == 4 &&
                        qua.HitObjects[4].Lane == 3 &&
                        qua.HitObjects[5].Lane == 2 &&
                        qua.HitObjects[6].Lane == 1);
        }

        [Fact]
        public void MirrorHitObjects7KP1()
        {
            var qua = new Qua { Mode = GameMode.Keys7, HasScratchKey = true };

            for (var i = 0; i < qua.GetKeyCount(); i++)
                qua.HitObjects.Add(new HitObjectInfo { Lane = i + 1 });

            qua.MirrorHitObjects();

            Assert.True(qua.HitObjects[0].Lane == 7 &&
                        qua.HitObjects[1].Lane == 6 &&
                        qua.HitObjects[2].Lane == 5 &&
                        qua.HitObjects[3].Lane == 4 &&
                        qua.HitObjects[4].Lane == 3 &&
                        qua.HitObjects[5].Lane == 2 &&
                        qua.HitObjects[6].Lane == 1 &&
                        qua.HitObjects[7].Lane == 8);
        }

        [Fact]
        public void NLN()
        {
            var qua = Qua.Parse(LN_CONVERSION_INPUT);
            qua.ApplyMods(ModIdentifier.NoLongNotes);
            var objects = qua.HitObjects.ToImmutableHashSet(HitObjectInfo.ByValueComparer);

            var expected = Qua.Parse("./Quaver/Resources/nln-output.qua");
            var expectedObjects = expected.HitObjects.ToImmutableHashSet(HitObjectInfo.ByValueComparer);

            Assert.True(objects.SetEquals(expectedObjects));
        }

        [Fact]
        public void Inverse()
        {
            var qua = Qua.Parse(LN_CONVERSION_INPUT);
            qua.ApplyMods(ModIdentifier.Inverse);
            var objects = qua.HitObjects.ToImmutableHashSet(HitObjectInfo.ByValueComparer);

            var expected = Qua.Parse("./Quaver/Resources/inverse-output.qua");
            var expectedObjects = expected.HitObjects.ToImmutableHashSet(HitObjectInfo.ByValueComparer);

            Assert.True(objects.SetEquals(expectedObjects));
        }

        [Fact]
        public void FullLN()
        {
            var qua = Qua.Parse(LN_CONVERSION_INPUT);
            qua.ApplyMods(ModIdentifier.FullLN);
            var objects = qua.HitObjects.ToImmutableHashSet(HitObjectInfo.ByValueComparer);

            var expected = Qua.Parse("./Quaver/Resources/fullln-output.qua");
            var expectedObjects = expected.HitObjects.ToImmutableHashSet(HitObjectInfo.ByValueComparer);

            Assert.True(objects.SetEquals(expectedObjects));
        }

        [Fact]
        public void InverseDoesNotAffectScratchLane()
        {
            var qua = new Qua { Mode = GameMode.Keys7, HasScratchKey = true };
            qua.TimingPoints.Add(new TimingPointInfo { Bpm = 100 });

            for (var i = 0; i < qua.GetKeyCount(); i++)
                qua.HitObjects.Add(new HitObjectInfo { Lane = i + 1 });
            for (var i = 0; i < qua.GetKeyCount(); i++)
                qua.HitObjects.Add(new HitObjectInfo { Lane = i + 1, StartTime = 10 });

            qua.ApplyMods(ModIdentifier.Inverse);

            Assert.True(qua.HitObjects.Where(x => x.Lane == 8).All(x => x.EndTime == 0));
        }

        [Fact]
        public void IssueQuaver592()
        {
            var qua = Qua.Parse("./Quaver/Resources/issue-quaver-592.qua");
            qua.ApplyMods(ModIdentifier.FullLN); // Should not throw.
        }

        [Fact]
        public void IssueQuaver721()
        {
            var qua = Qua.Parse("./Quaver/Resources/issue-quaver-721.qua");
            qua.ApplyMods(ModIdentifier.FullLN);

            var originalQua = Qua.Parse("./Quaver/Resources/issue-quaver-721.qua");

            // Full LN should preserve the object if it's the only object in a lane.
            Assert.True(qua.EqualByValue(originalQua));
            Assert.True(qua.IsValid());
        }

        [Fact]
        public void LoadFromStream()
        {
            var map = "./Quaver/Resources/fullln-output.qua";

            var buffer = File.ReadAllBytes(map);
            var byteArrayQua = Qua.Parse(buffer);
            var normalQua = Qua.Parse(map);

            var expectedObjects = normalQua.HitObjects.ToImmutableHashSet(HitObjectInfo.ByValueComparer);
            Assert.True(byteArrayQua.HitObjects.ToImmutableHashSet(HitObjectInfo.ByValueComparer).SetEquals(expectedObjects));
        }

        [Fact]
        public void SoundEffects()
        {
            var qua = Qua.Parse("./Quaver/Resources/sound-effects.qua");
            Assert.True(qua.IsValid());
            Assert.Equal(new[]
            {
                new CustomAudioSampleInfo()
                {
                    Path = "hello.wav",
                    UnaffectedByRate = false
                },
                new CustomAudioSampleInfo()
                {
                    Path = "world.mp3",
                    UnaffectedByRate = true
                }
            }, qua.CustomAudioSamples, CustomAudioSampleInfo.ByValueComparer);
            Assert.Equal(new[]
            {
                new SoundEffectInfo()
                {
                    StartTime = 123,
                    Sample = 2,
                    Volume = 100
                },
                new SoundEffectInfo()
                {
                    StartTime = 200,
                    Sample = 1,
                    Volume = 53
                }
            }, qua.SoundEffects, SoundEffectInfo.ByValueComparer);
        }

        [Fact]
        public void InvalidSampleIndex()
        {
            var qua = Qua.Parse("./Quaver/Resources/sound-effects-invalid-sample-index.qua", false);
            Assert.False(qua.IsValid());
        }

        [Fact]
        public void KeySounds()
        {
            var qua = Qua.Parse("./Quaver/Resources/keysounds.qua");
            Assert.True(qua.IsValid());
            Assert.Equal(new[]
            {
                new CustomAudioSampleInfo()
                {
                    Path = "hello.wav",
                    UnaffectedByRate = false
                },
                new CustomAudioSampleInfo()
                {
                    Path = "world.mp3",
                    UnaffectedByRate = true
                }
            }, qua.CustomAudioSamples, CustomAudioSampleInfo.ByValueComparer);
            Assert.Equal(new List<KeySoundInfo>
            {
                new KeySoundInfo
                {
                    Sample = 1,
                    Volume = 100
                },
                new KeySoundInfo
                {
                    Sample = 2,
                    Volume = 50
                }
            }, qua.HitObjects[0].KeySounds, KeySoundInfo.ByValueComparer);
            Assert.Equal(new List<KeySoundInfo>
            {
                new KeySoundInfo
                {
                    Sample = 2,
                    Volume = 100
                }
            }, qua.HitObjects[1].KeySounds, KeySoundInfo.ByValueComparer);
            Assert.Equal(new List<KeySoundInfo>(), qua.HitObjects[2].KeySounds, KeySoundInfo.ByValueComparer);
        }

        [Fact]
        public void InvalidKeySoundIndex()
        {
            var qua = Qua.Parse("./Quaver/Resources/keysounds-invalid-sample-index.qua", false);
            Assert.False(qua.IsValid());
        }

        [Fact]
        public void StableSorting()
        {
            const string Q = "./Quaver/Resources/stable-sorting.qua";
            var unsorted = new Deserializer().Deserialize<Qua>(File.ReadAllText(Q));
            var sorted = unsorted.DeepClone();
            sorted.Sort();

            Assert.Equal(unsorted.TimingPoints, sorted.TimingPoints, TimingPointInfo.ByValueComparer);
            Assert.Equal(unsorted.SliderVelocities, sorted.SliderVelocities, SliderVelocityInfo.ByValueComparer);
            Assert.Equal(unsorted.HitObjects, sorted.HitObjects, HitObjectInfo.ByValueComparer);
            Assert.Equal(unsorted.CustomAudioSamples, sorted.CustomAudioSamples, CustomAudioSampleInfo.ByValueComparer);
            Assert.Equal(unsorted.EditorLayers, sorted.EditorLayers, EditorLayerInfo.ByValueComparer);
            Assert.Equal(unsorted.Bookmarks, sorted.Bookmarks, BookmarkInfo.ByValueComparer);
        }

        [Fact]
        public void TimingGroupsComparison()
        {
            var q1 = new Qua();
            var q2 = new Qua();
            Assert.True(q1.EqualByValue(q2));

            q2.TimingGroups["a"] = new ScrollGroup();
            Assert.False(q1.EqualByValue(q2));

            q1.TimingGroups["a"] = new ScrollGroup();
            Assert.True(q1.EqualByValue(q2));

            ((ScrollGroup)q2.TimingGroups["a"]).ScrollVelocities.Add(new SliderVelocityInfo {Multiplier = 2});
            Assert.False(q1.EqualByValue(q2));

            ((ScrollGroup)q1.TimingGroups["a"]).ScrollVelocities.Add(new SliderVelocityInfo {Multiplier = 2});
            Assert.True(q1.EqualByValue(q2));
        }

        [Fact]
        public void SVNormalization()
        {
            var tests = new[]
            {
                "regression-1",
                "regression-2",
                "regression-3",
                "regression-4",
                "regression-5",
                "regression-6",
                "regression-7",
                "regression-8",
                "regression-9",
                "sample",
                "sv-at-first-timing-point",
                "sv-before-first-timing-point",
                "symphony",
                "timing-points-override-svs",
                "cheat",
            };

            foreach (var test in tests)
            {
                // These files were generated with plitki-map-qua (taken as ground truth) from its test suite.
                var pathNormalized = $"./Quaver/Resources/{test}.qua";
                var pathDenormalized = $"./Quaver/Resources/{test}-normalized.qua";

                var quaDenormalized = Qua.Parse(pathNormalized, false);
                var quaDenormalizedDeepClone = quaDenormalized.DeepClone();
                var quaNormalized = Qua.Parse(pathDenormalized, false);
                var quaNormalizedDeepClone = quaNormalized.DeepClone();

                // Check that the normalization gives the correct result.
                var quaDenormalizedNormalized = quaDenormalized.WithNormalizedSVs();
                Assert.True(quaDenormalized.EqualByValue(quaDenormalizedDeepClone), $"Expected normalization in {test} to not change the original content.");
                Assert.True(quaDenormalizedNormalized.EqualByValue(quaNormalized), $"Expected {test} to normalize correctly.");

                // Denormalization can move the first SV (it doesn't matter where to put the InitialScrollVelocity SV).
                // So check back-and-forth instead of just denormalization.
                var quaNormalizedDenormalizedNormalized = quaNormalized.WithDenormalizedSVs().WithNormalizedSVs();
                Assert.True(quaNormalized.EqualByValue(quaNormalizedDeepClone), $"Expected denormalization in {test} to not change the original content.");
                Assert.True(quaNormalizedDenormalizedNormalized.EqualByValue(quaNormalizedDeepClone), $"Expected {test} to remain the same after denormalization and subsequent normalization.");

                // Check that serializing and parsing the result does not change it.
                var bufferDenormalized = Encoding.UTF8.GetBytes(quaDenormalized.Serialize());
                var quaDenormalized2 = Qua.Parse(bufferDenormalized, false);
                Assert.True(quaDenormalizedDeepClone.EqualByValue(quaDenormalized2), $"Expected {test} denormalized to not change the original content.");
                Assert.True(quaDenormalized.EqualByValue(quaDenormalized2), $"Expected {test} denormalized to remain the same after serialization and parsing.");

                var bufferNormalized = Encoding.UTF8.GetBytes(quaNormalized.Serialize());
                var quaNormalized2 = Qua.Parse(bufferNormalized, false);
                Assert.True(quaNormalizedDeepClone.EqualByValue(quaNormalized2), $"Expected {test} normalized to not change the original content.");
                Assert.True(quaNormalized.EqualByValue(quaNormalized2), $"Expected {test} to normalized to remain the same after serialization and parsing.");
            }
        }

        [Fact]
        public void TrimToPreviewStripsMetadataAndSvsAndShiftsTimestamps()
        {
            var qua = new Qua
            {
                AudioFile = "audio.mp3",
                BackgroundFile = "bg.jpg",
                BannerFile = "banner.png",
                MapId = 123,
                MapSetId = 456,
                Mode = GameMode.Keys4,
                Title = "Test Song",
                Artist = "Test Artist",
                Source = "Test Album",
                Tags = "old tags",
                Creator = "Test Creator",
                DifficultyName = "Hard",
                Description = "Some description",
                Genre = "Electronic",
                SongPreviewTime = 10000,
                LegacyLNRendering = true,
                HasScratchKey = true,
                BPMDoesNotAffectScrollVelocity = true,
                InitialScrollVelocity = 1f
            };

            qua.EditorLayers.Add(new EditorLayerInfo { Name = "Layer 1" });
            qua.Bookmarks.Add(new BookmarkInfo { StartTime = 12000, Note = "Drop" });
            qua.CustomAudioSamples.Add(new CustomAudioSampleInfo { Path = "hit.wav" });
            qua.SoundEffects.Add(new SoundEffectInfo { StartTime = 11000, Sample = 1, Volume = 80 });

            // Measure length = 500ms * 4 = 2000ms.
            // Measures at 500, 2500, 4500, 6500, 8500, 10500...
            // Shifted by -10000 -> leading timing point should be at -1500ms.
            qua.TimingPoints.Add(new TimingPointInfo { StartTime = 500, Bpm = 120, Signature = TimeSignature.Quadruple });
            qua.TimingPoints.Add(new TimingPointInfo { StartTime = 15000, Bpm = 180, Signature = TimeSignature.Triple });
            qua.TimingPoints.Add(new TimingPointInfo { StartTime = 25000, Bpm = 200, Signature = TimeSignature.Quadruple });

            qua.SliderVelocities.Add(new SliderVelocityInfo { StartTime = 2000, Multiplier = 2.5f });
            qua.ScrollSpeedFactors.Add(new ScrollSpeedFactorInfo { StartTime = 12000, Multiplier = 0.5f });
            qua.TimingGroups["custom"] = new ScrollGroup
            {
                ScrollVelocities = { new SliderVelocityInfo { StartTime = 11000, Multiplier = 3.0f } }
            };

            // Before preview
            qua.HitObjects.Add(new HitObjectInfo { StartTime = 2000, Lane = 1 });
            // LN spanning into preview start (should clamp StartTime to 0, EndTime to 2000)
            qua.HitObjects.Add(new HitObjectInfo { StartTime = 9000, EndTime = 12000, Lane = 2 });
            // Regular note inside preview with keysound, custom timing group, editor layer, and mine type
            qua.HitObjects.Add(new HitObjectInfo
            {
                StartTime = 11000,
                Lane = 3,
                Type = HitObjectType.Mine,
                EditorLayer = 1,
                TimingGroup = "custom",
                KeySounds = new List<KeySoundInfo> { new KeySoundInfo { Sample = 1, Volume = 80 } }
            });
            // LN spanning past preview end (should clamp EndTime to 10000)
            qua.HitObjects.Add(new HitObjectInfo { StartTime = 18000, EndTime = 22000, Lane = 4 });
            // After preview
            qua.HitObjects.Add(new HitObjectInfo { StartTime = 21000, Lane = 1 });

            var originalClone = qua.DeepClone();
            var trimmed = qua.TrimToPreview(10000);

            // Original Qua should not be mutated
            Assert.True(qua.EqualByValue(originalClone));

            // Basic metadata preserved, extraneous metadata stripped
            Assert.Equal(123, trimmed.MapId);
            Assert.Equal(456, trimmed.MapSetId);
            Assert.Equal(GameMode.Keys4, trimmed.Mode);
            Assert.Equal("Test Song", trimmed.Title);
            Assert.Equal("Test Artist", trimmed.Artist);
            Assert.Equal("Test Creator", trimmed.Creator);
            Assert.Equal("Hard", trimmed.DifficultyName);
            Assert.True(trimmed.LegacyLNRendering);
            Assert.True(trimmed.HasScratchKey);
            Assert.Equal(0, trimmed.SongPreviewTime);
            Assert.Equal("1", trimmed.Tags);

            Assert.Null(trimmed.AudioFile);
            Assert.Null(trimmed.BackgroundFile);
            Assert.Null(trimmed.BannerFile);
            Assert.Null(trimmed.Source);
            Assert.Null(trimmed.Description);
            Assert.Null(trimmed.Genre);
            Assert.Empty(trimmed.EditorLayers);
            Assert.Empty(trimmed.Bookmarks);
            Assert.Empty(trimmed.CustomAudioSamples);
            Assert.Empty(trimmed.SoundEffects);

            // All SVs, SSFs, and custom timing groups removed
            Assert.True(trimmed.BPMDoesNotAffectScrollVelocity);
            Assert.Equal(1f, trimmed.InitialScrollVelocity);
            Assert.Empty(trimmed.SliderVelocities);
            Assert.Empty(trimmed.ScrollSpeedFactors);
            Assert.Equal(2, trimmed.TimingGroups.Count);
            Assert.Empty(trimmed.GlobalScrollGroup.ScrollVelocities);
            Assert.Empty(trimmed.GlobalScrollGroup.ScrollSpeedFactors);
            Assert.False(trimmed.HasScrollVelocities());

            // Timing points trimmed and shifted with phase preserved
            Assert.Equal(2, trimmed.TimingPoints.Count);
            Assert.Equal(-1500f, trimmed.TimingPoints[0].StartTime);
            Assert.Equal(120f, trimmed.TimingPoints[0].Bpm);
            Assert.Equal(TimeSignature.Quadruple, trimmed.TimingPoints[0].Signature);
            Assert.Equal(5000f, trimmed.TimingPoints[1].StartTime);
            Assert.Equal(180f, trimmed.TimingPoints[1].Bpm);
            Assert.Equal(TimeSignature.Triple, trimmed.TimingPoints[1].Signature);

            // Hit objects trimmed, shifted, clamped, and stripped of keysounds/groups/layers
            Assert.Equal(3, trimmed.HitObjects.Count);
            Assert.Equal(0, trimmed.HitObjects[0].StartTime);
            Assert.Equal(2000, trimmed.HitObjects[0].EndTime);
            Assert.Equal(2, trimmed.HitObjects[0].Lane);

            Assert.Equal(1000, trimmed.HitObjects[1].StartTime);
            Assert.Equal(0, trimmed.HitObjects[1].EndTime);
            Assert.Equal(3, trimmed.HitObjects[1].Lane);
            Assert.Equal(HitObjectType.Mine, trimmed.HitObjects[1].Type);
            Assert.Equal(0, trimmed.HitObjects[1].EditorLayer);
            Assert.Equal(Qua.DefaultScrollGroupId, trimmed.HitObjects[1].TimingGroup);
            Assert.Empty(trimmed.HitObjects[1].KeySounds);

            Assert.Equal(8000, trimmed.HitObjects[2].StartTime);
            Assert.Equal(10000, trimmed.HitObjects[2].EndTime);
            Assert.Equal(4, trimmed.HitObjects[2].Lane);

            // Must be valid and round-trip through Serialize/Parse with checkValidity: true
            Assert.True(trimmed.IsValid());
            var serialized = trimmed.Serialize();
            var reparsed = Qua.Parse(Encoding.UTF8.GetBytes(serialized), true);
            Assert.True(reparsed.IsValid());
            Assert.Equal("1", reparsed.Tags);
            Assert.Equal(3, reparsed.HitObjects.Count);
            Assert.Equal(2, reparsed.TimingPoints.Count);
            Assert.Empty(reparsed.SliderVelocities);
        }

        [Fact]
        public void TrimToPreviewDetectsSvsCorrectly()
        {
            // Case 1: No SVs (constant BPM, SV multiplier within [0.99, 1.01]) -> Tags = "0"
            var noSvQua = new Qua
            {
                Mode = GameMode.Keys4,
                BPMDoesNotAffectScrollVelocity = true,
                InitialScrollVelocity = 1f
            };
            noSvQua.TimingPoints.Add(new TimingPointInfo { StartTime = 0, Bpm = 120 });
            noSvQua.TimingPoints.Add(new TimingPointInfo { StartTime = 5000, Bpm = 180 });
            noSvQua.SliderVelocities.Add(new SliderVelocityInfo { StartTime = 1000, Multiplier = 1.0f });
            noSvQua.SliderVelocities.Add(new SliderVelocityInfo { StartTime = 2000, Multiplier = 1.005f });
            noSvQua.SliderVelocities.Add(new SliderVelocityInfo { StartTime = 3000, Multiplier = 0.995f });
            noSvQua.HitObjects.Add(new HitObjectInfo { StartTime = 1000, Lane = 1 });

            var trimmedNoSv = noSvQua.TrimToPreview();
            Assert.Equal("0", trimmedNoSv.Tags);
            Assert.True(trimmedNoSv.IsValid());

            // Case 2: Denormalized BPM change (BPM affects SV) -> Tags = "1"
            var bpmSvQua = new Qua
            {
                Mode = GameMode.Keys4,
                BPMDoesNotAffectScrollVelocity = false
            };
            bpmSvQua.TimingPoints.Add(new TimingPointInfo { StartTime = 0, Bpm = 120 });
            bpmSvQua.TimingPoints.Add(new TimingPointInfo { StartTime = 5000, Bpm = 180 });
            bpmSvQua.HitObjects.Add(new HitObjectInfo { StartTime = 1000, Lane = 1 });
            bpmSvQua.HitObjects.Add(new HitObjectInfo { StartTime = 15000, Lane = 2 });

            var trimmedBpmSv = bpmSvQua.TrimToPreview();
            Assert.Equal("1", trimmedBpmSv.Tags);
            Assert.True(trimmedBpmSv.IsValid());

            // Case 3: SV only in a custom scroll group -> Tags = "1"
            var customGroupSvQua = new Qua
            {
                Mode = GameMode.Keys4,
                BPMDoesNotAffectScrollVelocity = true,
                InitialScrollVelocity = 1f
            };
            customGroupSvQua.TimingPoints.Add(new TimingPointInfo { StartTime = 0, Bpm = 150 });
            customGroupSvQua.TimingGroups["g1"] = new ScrollGroup
            {
                ScrollVelocities = { new SliderVelocityInfo { StartTime = 20000, Multiplier = 0.5f } }
            };
            customGroupSvQua.HitObjects.Add(new HitObjectInfo { StartTime = 1000, Lane = 1 });

            var trimmedCustomGroupSv = customGroupSvQua.TrimToPreview();
            Assert.Equal("1", trimmedCustomGroupSv.Tags);
            Assert.True(trimmedCustomGroupSv.IsValid());

            // Case 4: SSF only -> Tags = "1"
            var ssfQua = new Qua
            {
                Mode = GameMode.Keys4,
                BPMDoesNotAffectScrollVelocity = true,
                InitialScrollVelocity = 1f
            };
            ssfQua.TimingPoints.Add(new TimingPointInfo { StartTime = 0, Bpm = 150 });
            ssfQua.ScrollSpeedFactors.Add(new ScrollSpeedFactorInfo { StartTime = 20000, Multiplier = 1.5f });
            ssfQua.HitObjects.Add(new HitObjectInfo { StartTime = 1000, Lane = 1 });

            var trimmedSsf = ssfQua.TrimToPreview();
            Assert.Equal("1", trimmedSsf.Tags);
            Assert.True(trimmedSsf.IsValid());
        }

        [Fact]
        public void TrimToPreviewReturnsEmptyHitObjectsWhenPreviewWindowEmpty()
        {
            var qua = new Qua
            {
                Mode = GameMode.Keys4,
                SongPreviewTime = 50000,
                BPMDoesNotAffectScrollVelocity = true,
                InitialScrollVelocity = 1f
            };
            qua.TimingPoints.Add(new TimingPointInfo { StartTime = 0, Bpm = 120 });
            qua.HitObjects.Add(new HitObjectInfo { StartTime = 3000, Lane = 1 });
            qua.HitObjects.Add(new HitObjectInfo { StartTime = 6000, Lane = 2 });
            qua.HitObjects.Add(new HitObjectInfo { StartTime = 20000, Lane = 3 });

            var trimmed = qua.TrimToPreview(10000);

            Assert.Empty(trimmed.HitObjects);
            Assert.Single(trimmed.TimingPoints);
            Assert.Equal("0", trimmed.Tags);

            var reparsed = Qua.Parse(Encoding.UTF8.GetBytes(trimmed.Serialize()), false);
            Assert.Empty(reparsed.HitObjects);
            Assert.Single(reparsed.TimingPoints);
        }
    }
}
