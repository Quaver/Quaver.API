using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Quaver.API.Enums;
using Quaver.API.Maps;
using Quaver.API.Maps.AutoMod;
using Quaver.API.Maps.AutoMod.Issues.Audio;
using Quaver.API.Maps.AutoMod.Issues.Autoplay;
using Quaver.API.Maps.AutoMod.Issues.HitObjects;
using Quaver.API.Maps.AutoMod.Issues.Images;
using Quaver.API.Maps.AutoMod.Issues.Map;
using Quaver.API.Maps.AutoMod.Issues.Mapset;
using Quaver.API.Maps.AutoMod.Issues.Metadata;
using Quaver.API.Maps.AutoMod.Issues.ScrollVelocities;
using Quaver.API.Maps.AutoMod.Issues.TimingPoints;
using SkiaSharp;
using Xunit;
using Xunit.Abstractions;

namespace Quaver.API.Tests.AutoMods
{
    public class TestCaseAutoMod
    {
        private readonly ITestOutputHelper testOutputHelper;

        public TestCaseAutoMod(ITestOutputHelper testOutputHelper) => this.testOutputHelper = testOutputHelper;

        [Fact]
        public void DetectShortLongNotes()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/short-ln.qua"));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueShortLongNote ln && ln.HitObject.Lane == 1);
        }

        [Fact]
        public void DetectObjectBeforeStart()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/object-before-start.qua"));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueObjectBeforeStart);
        }

        [Fact]
        public void DetectOverlappingStartTimes()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/overlap-start-times.qua"));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueOverlappingObjects issue
                                                 && issue.HitObjects.First().Lane == 1);
        }

        [Fact]
        public void DetectOverlappingLongNoteEnd()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/overlap-ln-end.qua"));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueOverlappingObjects issue
                                                 && issue.HitObjects.First().StartTime == 1090);
        }

        [Fact]
        public void DetectOverlapInsideLongNote()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/overlap-inside-ln.qua"));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueOverlappingObjects issue
                                                 && issue.HitObjects.First().StartTime == 545);
        }

        [Fact]
        public void DetectColumnMissingInAllColumns()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/object-missing-column.qua"));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueObjectInAllColumns issue
                                                 && issue.MissingColumns.Count == 1 && issue.MissingColumns.First() == 3);
        }

        [Fact]
        public void DetectOverlappingTimingPoints()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/overlap-timing-points.qua"));
            autoMod.Run();

            // ReSharper disable once CompareOfFloatsByEqualityOperator
            Assert.Contains(autoMod.Issues, x => x is AutoModeIssueTimingPointOverlap issue &&
                                                 issue.TimingPoints.First().StartTime == 545);
        }

        [Fact]
        public void DetectOverlappingScrollVelocities()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/overlap-sv.qua"));
            autoMod.Run();

            // ReSharper disable once CompareOfFloatsByEqualityOperator
            Assert.Contains(autoMod.Issues, x => x is AutoModIssueScrollVelocityOverlap issue &&
                                                 issue.ScrollVelocities.First().StartTime == 545);
        }

        [Fact]
        public void DetectAutoPlayFailure()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/autoplay-failure.qua"));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueAutoplayFailure);
        }

        [Fact]
        public void DetectExcessiveBreak()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/30-sec-break.qua"));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueExcessiveBreakTime);
        }

        [Fact]
        public void DetectShortMapLength()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/no-45-sec-map.qua"));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueMapLength);
        }

        [Fact]
        public void DetectIncorrectPreviewPoint()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/preview-point-1.qua", false));
            var autoMod2 = new AutoMod(Qua.Parse("./AutoMods/Resources/preview-point-2.qua", false));
            autoMod.Run();
            autoMod2.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssuePreviewPoint);
            Assert.Contains(autoMod2.Issues, x => x is AutoModIssuePreviewPoint);
        }

        [Fact]
        public void DetectNonRomanizedCharacters()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/non-romanized.qua", false));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueNonRomanized issue &&
                                                 issue.Text.Contains("Artist"));
        }

        [Fact]
        public void DetectNonStandardizedCharacters()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/non-standardized.qua", false));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueNonStandardizedMetadata issue &&
                                                 issue.Text.Contains("Artist"));
            Assert.Contains(autoMod.Issues, x => x is AutoModIssueNonStandardizedMetadata issue &&
                                                 issue.Text.Contains("Title"));
        }

        [Fact]
        public void DetectNonCommaSeparatedTags()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/non-comma-separated-tags.qua", false));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueNonCommaSeparatedTags);
        }

        [Fact]
        public void DetectNoBackgroundFile()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/no-bg-file.qua", false));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueNoBackground);
        }

        [Fact]
        public void DetectLargeBackgroundFile()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/large-bg-file.qua", false));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueImageTooLarge issue && issue.Item == "background");
            Assert.Contains(autoMod.Issues, x => x is AutoModIssueImageResolution issue && issue.Item == "background");
        }

        [Fact]
        public void DetectLargeBannerFile()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/large-banner.qua", false));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueImageTooLarge issue && issue.Item == "banner");
            Assert.Contains(autoMod.Issues, x => x is AutoModIssueImageResolution issue && issue.Item == "banner");
        }

        [Fact]
        public void DetectSmallBackgroundResolution()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/small-bg-resolution.qua", false));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueImageResolution);
        }

        [Theory]
        [InlineData(1280, 720, false)]
        [InlineData(2560, 1440, false)]
        [InlineData(1279, 720, true)]
        [InlineData(2561, 1440, true)]
        public void DetectBackgroundResolutionBounds(int width, int height, bool expectIssue)
        {
            RunWithTempDirectory(dir =>
            {
                var bgName = "bg.png";
                WriteEncodedImage(Path.Combine(dir, bgName), width, height, SKEncodedImageFormat.Png);

                var autoMod = RunImageAutoMod(dir, bgName);

                if (expectIssue)
                    Assert.Contains(autoMod.Issues, x => x is AutoModIssueImageResolution issue && issue.Item == "background");
                else
                    Assert.DoesNotContain(autoMod.Issues, x => x is AutoModIssueImageResolution issue && issue.Item == "background");
            });
        }

        [Theory]
        [InlineData(421, 82, false)]
        [InlineData(1263, 246, false)]
        [InlineData(420, 82, true)]
        [InlineData(1264, 246, true)]
        public void DetectBannerResolutionBounds(int width, int height, bool expectIssue)
        {
            RunWithTempDirectory(dir =>
            {
                var bannerName = "banner.png";
                WriteEncodedImage(Path.Combine(dir, bannerName), width, height, SKEncodedImageFormat.Png);

                var autoMod = RunImageAutoMod(dir, backgroundFile: null, bannerFile: bannerName);

                if (expectIssue)
                    Assert.Contains(autoMod.Issues, x => x is AutoModIssueImageResolution issue && issue.Item == "banner");
                else
                    Assert.DoesNotContain(autoMod.Issues, x => x is AutoModIssueImageResolution issue && issue.Item == "banner");
            });
        }

        [Theory]
        [InlineData("bg.png", SKEncodedImageFormat.Png)]
        [InlineData("bg.jpg", SKEncodedImageFormat.Jpeg)]
        [InlineData("bg.webp", SKEncodedImageFormat.Webp)]
        public void DetectImageResolutionAcrossSkiaEncodedFormats(string fileName, SKEncodedImageFormat format)
        {
            RunWithTempDirectory(dir =>
            {
                var path = Path.Combine(dir, fileName);

                WriteEncodedImage(path, 1280, 720, format);
                var validAutoMod = RunImageAutoMod(dir, fileName);
                Assert.DoesNotContain(validAutoMod.Issues, x => x is AutoModIssueImageResolution issue && issue.Item == "background");

                WriteEncodedImage(path, 640, 360, format);
                var invalidAutoMod = RunImageAutoMod(dir, fileName);
                Assert.Contains(invalidAutoMod.Issues, x => x is AutoModIssueImageResolution issue && issue.Item == "background");
            });
        }

        [Fact]
        public void DetectImageResolutionForGifAndTopDownBmp()
        {
            RunWithTempDirectory(dir =>
            {
                var gifPath = Path.Combine(dir, "bg.gif");
                WriteMinimalGif(gifPath, 640, 360);
                var gifAutoMod = RunImageAutoMod(dir, "bg.gif");
                Assert.Contains(gifAutoMod.Issues, x => x is AutoModIssueImageResolution issue && issue.Item == "background");

                var bmpPath = Path.Combine(dir, "bg.bmp");
                WriteMinimalTopDownBmp(bmpPath, 1280, 720);
                var bmpAutoMod = RunImageAutoMod(dir, "bg.bmp");
                Assert.DoesNotContain(bmpAutoMod.Issues, x => x is AutoModIssueImageResolution issue && issue.Item == "background");
            });
        }

        [Fact]
        public void DetectImageResolutionWithUnicodeFilePath()
        {
            RunWithTempDirectory(dir =>
            {
                var unicodeDir = Path.Combine(dir, "曲フォルダ_한글");
                Directory.CreateDirectory(unicodeDir);

                var fileName = "背景_テスト_café.png";
                WriteEncodedImage(Path.Combine(unicodeDir, fileName), 640, 360, SKEncodedImageFormat.Png);

                var autoMod = RunImageAutoMod(unicodeDir, fileName);
                Assert.Contains(autoMod.Issues, x => x is AutoModIssueImageResolution issue && issue.Item == "background");
            });
        }

        [Fact]
        public void IgnoreCorruptAndEmptyImageFiles()
        {
            RunWithTempDirectory(dir =>
            {
                var emptyName = "empty.png";
                File.WriteAllBytes(Path.Combine(dir, emptyName), Array.Empty<byte>());
                var emptyAutoMod = RunImageAutoMod(dir, emptyName);
                Assert.DoesNotContain(emptyAutoMod.Issues, x => x is AutoModIssueImageResolution);

                var corruptName = "corrupt.jpg";
                File.WriteAllBytes(Path.Combine(dir, corruptName), new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 });
                var corruptAutoMod = RunImageAutoMod(dir, corruptName);
                Assert.DoesNotContain(corruptAutoMod.Issues, x => x is AutoModIssueImageResolution);
            });
        }

        [Fact]
        public void DetectImageResolutionWhileFileIsOpenConcurrently()
        {
            RunWithTempDirectory(dir =>
            {
                var fileName = "locked.png";
                var path = Path.Combine(dir, fileName);
                WriteEncodedImage(path, 640, 360, SKEncodedImageFormat.Png);

                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var autoMod = RunImageAutoMod(dir, fileName);
                    Assert.Contains(autoMod.Issues, x => x is AutoModIssueImageResolution issue && issue.Item == "background");
                }
            });
        }

        private static AutoMod RunImageAutoMod(string dir, string backgroundFile, string bannerFile = null)
        {
            var quaPath = Path.Combine(dir, "map.qua");
            var qua = new Qua
            {
                Mode = GameMode.Keys4,
                Artist = "Artist",
                Title = "Title",
                BackgroundFile = backgroundFile ?? "",
                BannerFile = bannerFile ?? ""
            };

            qua.Save(quaPath);

            var autoMod = new AutoMod(Qua.Parse(quaPath, false));
            autoMod.Run();
            return autoMod;
        }

        private static void RunWithTempDirectory(Action<string> action)
        {
            var dir = Path.Combine(Path.GetTempPath(), $"quaver_automod_test_{Guid.NewGuid():N}");
            Directory.CreateDirectory(dir);

            try
            {
                action(dir);
            }
            finally
            {
                if (Directory.Exists(dir))
                    Directory.Delete(dir, true);
            }
        }

        private static void WriteEncodedImage(string path, int width, int height, SKEncodedImageFormat format)
        {
            using (var bitmap = new SKBitmap(width, height))
            using (var image = SKImage.FromBitmap(bitmap))
            using (var data = image.Encode(format, 80))
            using (var stream = File.Create(path))
            {
                data.SaveTo(stream);
            }
        }

        private static void WriteMinimalGif(string path, ushort width, ushort height)
        {
            var bytes = new byte[]
            {
                0x47, 0x49, 0x46, 0x38, 0x39, 0x61,
                (byte)(width & 0xFF), (byte)((width >> 8) & 0xFF),
                (byte)(height & 0xFF), (byte)((height >> 8) & 0xFF),
                0x80, 0x00, 0x00,
                0x00, 0x00, 0x00, 0xFF, 0xFF, 0xFF,
                0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00,
                0x02, 0x02, 0x44, 0x01, 0x00,
                0x3B
            };

            File.WriteAllBytes(path, bytes);
        }

        private static void WriteMinimalTopDownBmp(string path, int width, int height)
        {
            using (var bw = new BinaryWriter(File.Create(path)))
            {
                bw.Write((byte)'B');
                bw.Write((byte)'M');
                bw.Write(54 + 4);
                bw.Write(0);
                bw.Write(54);
                bw.Write(40);
                bw.Write(width);
                bw.Write(-height);
                bw.Write((short)1);
                bw.Write((short)24);
                bw.Write(0);
                bw.Write(0);
                bw.Write(0);
                bw.Write(0);
                bw.Write(0);
                bw.Write(0);
                bw.Write(0);
            }
        }

        [Fact]
        public void DetectNotesAfterAudio()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/notes-after-audio.qua", false));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueObjectAfterAudioEnd);
        }

        [Fact]
        public void DetectTimingPointAfterAudio()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/timing-point-after-end.qua", false));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueTimingPointAfterAudioEnd);
        }

        [Fact]
        public void DetectScrollVelocityAfterAudio()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/sv-after-end.qua", false));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueScrollVelocityAfterEnd);
        }

        [Fact]
        public void DetectAudioBitrateTooHigh()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/high-bitrate.qua", false));
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueAudioBitrate issue
                                                       && issue.AudioFormat == "MP3"
                                                       && issue.MaxBitrate == AutoMod.MaxMp3AudioBitrate);
        }

        [Fact]
        public void AllowSupportedOggAudio()
        {
            var autoMod = new AutoMod(Qua.Parse("./AutoMods/Resources/wrong-audio-format.qua", false));
            autoMod.Run();

            Assert.NotNull(autoMod.AudioTrackInfo);
            Assert.DoesNotContain(autoMod.Issues, x => x is AutoModIssueAudioFormat);
            Assert.DoesNotContain(autoMod.Issues, x => x is AutoModIssueAudioBitrate);
        }

        [Fact]
        public void DetectOggAudioBitrateTooHigh()
        {
            var qua = Qua.Parse("./AutoMods/Resources/wrong-audio-format.qua", false);
            qua.AudioFile = "high-bitrate.ogg";

            var autoMod = new AutoMod(qua);
            autoMod.Run();

            Assert.DoesNotContain(autoMod.Issues, x => x is AutoModIssueAudioFormat);
            Assert.Contains(autoMod.Issues, x => x is AutoModIssueAudioBitrate issue
                                                       && issue.AudioFormat == "OGG"
                                                       && issue.MaxBitrate == AutoMod.MaxOggAudioBitrate);
        }

        [Fact]
        public void DetectUnsupportedAudioFormat()
        {
            var qua = Qua.Parse("./AutoMods/Resources/wrong-audio-format.qua", false);
            qua.AudioFile = "unsupported.wav";

            var autoMod = new AutoMod(qua);
            autoMod.Run();

            Assert.Contains(autoMod.Issues, x => x is AutoModIssueAudioFormat);
            Assert.DoesNotContain(autoMod.Issues, x => x is AutoModIssueAudioBitrate);
        }

        [Fact]
        public void DetectMapsetSpreadIssues()
        {
            var autoModMapset = new AutoModMapset(new List<Qua>()
            {
                Qua.Parse("./AutoMods/Resources/short-ln.qua", false)
            });

            autoModMapset.Run();

            Assert.Contains(autoModMapset.Issues, x => x is AutoModIssueMapsetSpreadLength);
        }

        [Fact]
        public void DetectMapsetMismatchedMetadata()
        {
            var autoModMapset = new AutoModMapset(new List<Qua>()
            {
                Qua.Parse("./AutoMods/Resources/mismatch-metadata-1.qua", false),
                Qua.Parse("./AutoMods/Resources/mismatch-metadata-2.qua", false)
            });

            autoModMapset.Run();

            Assert.True(autoModMapset.Issues.FindAll(x => x is AutoModIssueMismatchingMetadata).Count == 4);
        }

        [Fact]
        public void DetectMultiModeDiffNameIssues()
        {
            var autoModMapset = new AutoModMapset(new List<Qua>()
            {
                Qua.Parse("./AutoMods/Resources/multi-mode-diff-name-1.qua", false),
                Qua.Parse("./AutoMods/Resources/multi-mode-diff-name-2.qua", false)
            });

            autoModMapset.Run();

            Assert.Contains(autoModMapset.Issues, x => x is AutoModIssueMultiModeDiffName issue &&
                                                       issue.Map.Mode == GameMode.Keys7);
        }
    }
}
