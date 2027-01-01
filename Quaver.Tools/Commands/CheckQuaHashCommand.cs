using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Quaver.API.Helpers;
using Quaver.API.Maps;

namespace Quaver.Tools.Commands
{
    public class CheckQuaHashCommand : Command
    {
        private static readonly Regex HasEditorLayers = new(@"^EditorLayers:", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex HasCustomAudioSamples = new(@"^CustomAudioSamples:", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex HasSoundEffects = new(@"^SoundEffects:", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex HasKeySounds = new(@"^\s+KeySounds:", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex FloatFieldLine = new(@"^(\s*(?:-\s+)?(?:StartTime|Bpm|Multiplier|InitialScrollVelocity):\s*)(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)$", RegexOptions.Compiled);

        private string Dir { get; }

        private int? Limit { get; }

        private bool ShowIgnored { get; }

        public CheckQuaHashCommand(string[] args) : base(args)
        {
            if (args.Length < 2)
                throw new ArgumentException("Usage: -checkquahash <directory> [limit] [--show-ignored]");

            Dir = args[1];

            for (var i = 2; i < args.Length; i++)
            {
                if (args[i] == "--show-ignored")
                {
                    ShowIgnored = true;
                }
                else if (!Limit.HasValue && int.TryParse(args[i], out var limit) && limit > 0)
                {
                    Limit = limit;
                }
                else
                {
                    throw new ArgumentException($"Invalid argument: {args[i]}. Usage: -checkquahash <directory> [limit] [--show-ignored]");
                }
            }
        }

        public override void Execute()
        {
            if (!Directory.Exists(Dir))
                throw new DirectoryNotFoundException($"Directory not found: {Dir}");

            var files = Directory.EnumerateFiles(Dir, "*.qua", SearchOption.AllDirectories);

            if (Limit.HasValue)
                files = files.Take(Limit.Value);

            var consoleLock = new object();
            var checkedCount = 0;
            var matched = 0;
            var legacyIgnored = 0;
            var changed = 0;
            var rawMismatch = 0;
            var skipped = 0;
            var errors = 0;

            Parallel.ForEach(files, file =>
            {
                var fileName = Path.GetFileNameWithoutExtension(file);
                var dashIndex = fileName.LastIndexOf('-');

                if (dashIndex < 0 || dashIndex == fileName.Length - 1)
                {
                    Interlocked.Increment(ref skipped);
                    return;
                }

                var expectedHash = fileName.Substring(dashIndex + 1).ToLowerInvariant();
                var current = Interlocked.Increment(ref checkedCount);

                try
                {
                    var qua = Qua.Parse(file, false);
                    var serialized = qua.Serialize();
                    var actualHash = ComputeUtf8Md5(serialized);

                    if (actualHash == expectedHash)
                    {
                        Interlocked.Increment(ref matched);
                    }
                    else
                    {
                        var fileHash = CryptoHelper.FileToMd5(file);

                        if (fileHash == expectedHash)
                        {
                            var rawText = File.ReadAllText(file);
                            var ignoreReason = ClassifyIgnoredMismatch(rawText, serialized, qua, actualHash);

                            if (ignoreReason != null)
                            {
                                Interlocked.Increment(ref legacyIgnored);
                                if (ShowIgnored)
                                {
                                    lock (consoleLock)
                                        Console.WriteLine($"IGNORED ({ignoreReason}): {fileName}");
                                }
                            }
                            else
                            {
                                Interlocked.Increment(ref changed);
                                lock (consoleLock)
                                    Console.WriteLine($"CHANGED: {fileName} (expected: {expectedHash}, reserialized: {actualHash})");
                            }
                        }
                        else
                        {
                            Interlocked.Increment(ref rawMismatch);
                            lock (consoleLock)
                                Console.WriteLine($"RAW MISMATCH: {fileName} (filename: {expectedHash}, raw: {fileHash}, reserialized: {actualHash})");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref errors);
                    lock (consoleLock)
                        Console.WriteLine($"ERROR: {fileName} - {ex.Message}");
                }

                if (current % 1000 == 0)
                {
                    lock (consoleLock)
                        Console.WriteLine($"Progress: {current} checked ({matched} matched, {legacyIgnored} legacy ignored, {changed} changed, {rawMismatch} raw mismatch, {errors} errors)...");
                }
            });

            Console.WriteLine();
            Console.WriteLine($"Checked: {checkedCount} | Matched: {matched} | Legacy ignored: {legacyIgnored} | Changed: {changed} | Raw mismatch: {rawMismatch} | Skipped: {skipped} | Errors: {errors}");
        }

        private static string ClassifyIgnoredMismatch(string rawText, string serialized, Qua qua, string actualHash)
        {
            var missingFields = GetMissingLegacyFields(rawText, qua);

            if (missingFields.Count > 0)
            {
                var reparsed = Qua.Parse(Encoding.UTF8.GetBytes(serialized), false);
                var stableRoundTrip = qua.EqualByValue(reparsed) &&
                                      actualHash == ComputeUtf8Md5(reparsed.Serialize());

                return stableRoundTrip ? $"missing: {string.Join(", ", missingFields)}" : null;
            }

            return ClassifyLineDiffs(rawText, serialized);
        }

        private static string ClassifyLineDiffs(string rawText, string serialized)
        {
            var rawLines = SplitNormalizedLines(rawText);
            var serLines = SplitNormalizedLines(serialized);

            if (rawLines.Length != serLines.Length)
                return null;

            var floatDiffs = 0;

            for (var i = 0; i < rawLines.Length; i++)
            {
                if (rawLines[i] == serLines[i])
                    continue;

                if (!AreEquivalentFloatLines(rawLines[i], serLines[i]))
                    return null;

                floatDiffs++;
            }

            return floatDiffs == 0 ? "line endings/EOF whitespace" : "float precision";
        }

        private static string[] SplitNormalizedLines(string text) =>
            text.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');

        private static bool AreEquivalentFloatLines(string rawLine, string serLine)
        {
            var rawMatch = FloatFieldLine.Match(rawLine);
            var serMatch = FloatFieldLine.Match(serLine);

            if (!rawMatch.Success || !serMatch.Success)
                return false;

            if (rawMatch.Groups[1].Value != serMatch.Groups[1].Value)
                return false;

            if (!TryParseInvariantFloat(rawMatch.Groups[2].Value, out var rawVal) ||
                !TryParseInvariantFloat(serMatch.Groups[2].Value, out var serVal))
                return false;

            return rawVal == serVal;
        }

        private static bool TryParseInvariantFloat(string value, out float result) =>
            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result);

        private static List<string> GetMissingLegacyFields(string rawText, Qua qua)
        {
            var missing = new List<string>();

            if (!HasEditorLayers.IsMatch(rawText))
                missing.Add("EditorLayers");
            if (!HasCustomAudioSamples.IsMatch(rawText))
                missing.Add("CustomAudioSamples");
            if (!HasSoundEffects.IsMatch(rawText))
                missing.Add("SoundEffects");
            if (qua.HitObjects.Count > 0 && !HasKeySounds.IsMatch(rawText))
                missing.Add("KeySounds");

            return missing;
        }

        // Hashes UTF-8 bytes to match what Qua.Save() + CryptoHelper.FileToMd5() produce
        // (CryptoHelper.StringToMd5 uses Encoding.ASCII, which collapses non-ASCII characters).
        private static string ComputeUtf8Md5(string input)
        {
            var hashBytes = MD5.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }
    }
}
