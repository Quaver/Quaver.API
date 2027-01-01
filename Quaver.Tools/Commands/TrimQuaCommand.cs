using System;
using System.IO;
using Quaver.API.Maps;

namespace Quaver.Tools.Commands
{
    public class TrimQuaCommand : Command
    {
        private string InputPath { get; }

        private string OutputPath { get; }

        private int DurationMs { get; } = 10000;

        public TrimQuaCommand(string[] args) : base(args)
        {
            if (args.Length < 3)
                throw new ArgumentException("Usage: -trimqua <file_path.qua> <output_path.qua> [duration_ms]");

            InputPath = args[1];
            OutputPath = args[2];

            if (args.Length >= 4)
                DurationMs = int.Parse(args[3]);
        }

        public override void Execute()
        {
            var qua = Qua.Parse(InputPath, false);
            var trimmed = qua.TrimToPreview(DurationMs);

            var outputDir = Path.GetDirectoryName(OutputPath);
            if (!string.IsNullOrEmpty(outputDir))
                Directory.CreateDirectory(outputDir);

            trimmed.Save(OutputPath);
        }
    }
}
