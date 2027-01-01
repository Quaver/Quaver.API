using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Quaver.API.Enums;
using Quaver.API.Helpers;
using Quaver.API.Maps;
using Quaver.API.Maps.Structures;
using Xunit;

namespace Quaver.API.Tests.Quaver
{
    public class TestCaseQuaHash
    {
        // Hashes UTF-8 bytes to match what Qua.Save() + CryptoHelper.FileToMd5() produce
        // (CryptoHelper.StringToMd5 uses Encoding.ASCII, which collapses non-ASCII characters).
        private static string ComputeUtf8Md5(string input)
        {
            using var md5 = MD5.Create();
            var hashBytes = md5.ComputeHash(Encoding.UTF8.GetBytes(input));
            return BitConverter.ToString(hashBytes).Replace("-", string.Empty).ToLowerInvariant();
        }

        /// <summary>
        ///     Verifies that parsing and re-serializing known .qua files produces the exact same UTF-8 MD5 hash
        ///     as the YamlDotNet 5.1.0 baseline.
        ///     To add custom files: place them in Quaver.API.Tests/Quaver/Resources/ (already copied to output)
        ///     and add an [InlineData] entry below.
        /// </summary>
        [Theory]
        [InlineData("./Quaver/Resources/ln-conversion-input.qua", "88e600b82169cb8ca6a162adb8a5e391")]
        [InlineData("./Quaver/Resources/keysounds.qua", "3d62d8133bb8fdafaf5ccc597d7443c8")]
        [InlineData("./Quaver/Resources/sound-effects.qua", "a90c7952cf5a209a2f5bc52daf78eed7")]
        [InlineData("./Quaver/Resources/stable-sorting.qua", "5e0affff24c44a42ee408f58d3cb20fe")]
        [InlineData("./Quaver/Resources/sample.qua", "605aa618c49e081b6f1e3f489db77c17")]
        [InlineData("./Quaver/Resources/sample-normalized.qua", "121cc5b0861da6fe0557999d9d7205d4")]
        [InlineData("./Quaver/Resources/cheat.qua", "a2ca2f83de39fa6b90a6bd9ed11eceee")]
        [InlineData("./Quaver/Resources/cheat-normalized.qua", "32afc4ab1472b4f1c39e1a7e8b122d0e")]
        [InlineData("./Quaver/Resources/symphony.qua", "479491170d18a6447c447f62dd573888")]
        [InlineData("./Quaver/Resources/symphony-normalized.qua", "2119d8e5bc04674dbee8134a3b76c988")]
        [InlineData("./Quaver/Resources/regression-8.qua", "ea1b87f3f34e1636bbcc5f8edb9259cd")]
        [InlineData("./Quaver/Resources/timing-points-override-svs.qua", "00d72b79e1a5b8c01ad5d27ff4855dc0")]
        [InlineData("./Osu/Resources/Camellia - Backbeat Maniac (Evening) [Rewind VIP].qua", "5d31707cf51fbd454a2c0710a4d6ceea")]
        [InlineData("./Osu/Resources/Glide-sound-effects.qua", "bd9bb1742ccfe8c2afac24484806f3aa")]
        [InlineData("./Osu/Resources/hitsounds.qua", "3a8acdf13f68823e1fadfa9a994c148b")]
        [InlineData("./Osu/Resources/keysound-zero-volume.qua", "60bd0e4043d363f8b071df541d53f3ca")]
        [InlineData("./Osu/Resources/megalovania.qua", "02f2308b622c7e759d393cdaef8a33d8")]
        [InlineData("./AutoMods/Resources/non-romanized.qua", "c328024409b1e4a88278e6df398f61f8")]
        [InlineData("./AutoMods/Resources/non-standardized.qua", "d7f2427c5e2cb6a9e43982ec5b58474b")]
        public void VerifyQuaSerializationHash(string path, string expectedMd5)
        {
            var qua = Qua.Parse(path, false);
            var serialized = qua.Serialize();
            var actualMd5 = ComputeUtf8Md5(serialized);

            Assert.Equal(expectedMd5, actualMd5);

            var reparsed = Qua.Parse(Encoding.UTF8.GetBytes(serialized), false);
            Assert.True(qua.EqualByValue(reparsed), $"Round-trip value mismatch for {path}");
        }

        /// <summary>
        ///     Verifies both the raw file MD5 and the parse -> serialize UTF-8 MD5 for user-provided real maps
        ///     (including large SV/SSF/TimingGroup maps, Unicode, quoting edge cases, and high-precision floats).
        /// </summary>
        [Theory]
        [InlineData("./Quaver/Resources/197616.qua", "9c25bae898931d823aed64e6d93983cd")]
        [InlineData("./Quaver/Resources/188339.qua", "f34425abb5a10b4a117cb5b761f53619")]
        [InlineData("./Quaver/Resources/193398.qua", "093cb9fb3339696526f25a238ac8ccc0")]
        [InlineData("./Quaver/Resources/178991.qua", "da9eb6ba7d17d3eb4982a66001f5fdc2")]
        [InlineData("./Quaver/Resources/202165.qua", "d98e9efded9c4d6e8c58f564192e7b69")]
        [InlineData("./Quaver/Resources/193088.qua", "f0b2172a8ef8b4faf1a534a2c78ad73f")]
        public void VerifyProvidedQuaHash(string path, string expectedMd5)
        {
            Assert.Equal(expectedMd5, CryptoHelper.FileToMd5(path));

            var qua = Qua.Parse(path, false);
            var serialized = qua.Serialize();
            var serializedMd5 = ComputeUtf8Md5(serialized);

            Assert.Equal(expectedMd5, serializedMd5);

            var reparsed = Qua.Parse(Encoding.UTF8.GetBytes(serialized), false);
            Assert.True(qua.EqualByValue(reparsed), $"Round-trip value mismatch for {path}");
        }

        /// <summary>
        ///     Verifies serialization hash stability for features not covered by the existing .qua fixtures
        ///     (TimingGroups / !ScrollGroup, ScrollSpeedFactors, Bookmarks, EditorLayers, Mines,
        ///     special YAML strings, and Unicode metadata).
        /// </summary>
        [Fact]
        public void VerifySyntheticQuaSerializationHash()
        {
            var qua = new Qua
            {
                AudioFile = "audio.mp3",
                BackgroundFile = "bg.jpg",
                BannerFile = "banner.png",
                MapId = 12345,
                MapSetId = 67890,
                Mode = GameMode.Keys7,
                Title = "Re:End of a Dream \"VIP\" #1",
                Artist = "テスト・アーティスト café",
                Source = "Album: Vol. 2",
                Tags = "electronic, rhythm, 7k",
                Creator = "Mapper Name",
                DifficultyName = "Insane [1.25x]",
                Description = "Line 1\nLine 2: with colon",
                Genre = "Electronic",
                SongPreviewTime = 15250,
                HasScratchKey = true,
                LegacyLNRendering = true,
                BPMDoesNotAffectScrollVelocity = true,
                InitialScrollVelocity = 1.25f,
                CustomAudioSamples = new List<CustomAudioSampleInfo>
                {
                    new CustomAudioSampleInfo { Path = "hit.wav", UnaffectedByRate = false },
                    new CustomAudioSampleInfo { Path = "voice.mp3", UnaffectedByRate = true }
                }
            };

            qua.EditorLayers.Add(new EditorLayerInfo { Name = "SV Layer", Hidden = false, ColorRgb = "255,128,0" });
            qua.EditorLayers.Add(new EditorLayerInfo { Name = "Mines", Hidden = true });

            qua.Bookmarks.Add(new BookmarkInfo { StartTime = 1000, Note = "Intro" });
            qua.Bookmarks.Add(new BookmarkInfo { StartTime = 2500, Note = "Drop: #1", ColorRgb = "255,0,128" });

            qua.SoundEffects.Add(new SoundEffectInfo { StartTime = 500, Sample = 1, Volume = 100 });
            qua.SoundEffects.Add(new SoundEffectInfo { StartTime = 1250.5f, Sample = 2, Volume = 65 });

            qua.TimingPoints.Add(new TimingPointInfo { StartTime = 0, Bpm = 180.5f, Signature = TimeSignature.Quadruple, Hidden = false });
            qua.TimingPoints.Add(new TimingPointInfo { StartTime = 2000, Bpm = 133.333f, Signature = TimeSignature.Triple, Hidden = true });

            qua.SliderVelocities.Add(new SliderVelocityInfo { StartTime = 500, Multiplier = 0.001f });
            qua.SliderVelocities.Add(new SliderVelocityInfo { StartTime = 1500, Multiplier = -1.5f });
            qua.SliderVelocities.Add(new SliderVelocityInfo { StartTime = 2500, Multiplier = 2.0f });

            qua.ScrollSpeedFactors.Add(new ScrollSpeedFactorInfo { StartTime = 1000, Multiplier = 0.5f });
            qua.ScrollSpeedFactors.Add(new ScrollSpeedFactorInfo { StartTime = 2000, Multiplier = 1.75f });

            qua.HitObjects.Add(new HitObjectInfo
            {
                StartTime = 1000,
                Lane = 1,
                HitSound = HitSounds.Whistle | HitSounds.Clap,
                KeySounds = new List<KeySoundInfo>
                {
                    new KeySoundInfo { Sample = 1, Volume = 100 },
                    new KeySoundInfo { Sample = 2, Volume = 42 }
                }
            });
            qua.HitObjects.Add(new HitObjectInfo
            {
                StartTime = 1500,
                EndTime = 2250,
                Lane = 4,
                HitSound = HitSounds.Normal,
                EditorLayer = 1,
                TimingGroup = "custom_group"
            });
            qua.HitObjects.Add(new HitObjectInfo
            {
                StartTime = 2500,
                Lane = 8,
                HitSound = HitSounds.Normal,
                Type = HitObjectType.Mine,
                EditorLayer = 2,
                TimingGroup = Qua.DefaultScrollGroupId
            });

            qua.TimingGroups["custom_group"] = new ScrollGroup
            {
                ColorRgb = "0,255,128",
                InitialScrollVelocity = 0.75f,
                ScrollVelocities =
                {
                    new SliderVelocityInfo { StartTime = 1200, Multiplier = 1.5f }
                },
                ScrollSpeedFactors =
                {
                    new ScrollSpeedFactorInfo { StartTime = 1600, Multiplier = 0.8f }
                }
            };

            qua.GlobalScrollGroup.ScrollVelocities.Add(new SliderVelocityInfo { StartTime = 3000, Multiplier = 1.1f });

            var serialized = qua.Serialize();
            var actualMd5 = ComputeUtf8Md5(serialized);

            Assert.Equal("c3707804cbfe1175016d27d33fd2fcc0", actualMd5);

            var reparsed = Qua.Parse(Encoding.UTF8.GetBytes(serialized), false);
            Assert.True(qua.EqualByValue(reparsed), "Round-trip value mismatch for synthetic Qua");
        }
    }
}
