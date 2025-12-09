using ImageMagick;
using ImageMagick.Drawing;

namespace RetroifyImage
{
    public static class Retroify
    {
        public static void ExecCommandLine(string[] args)
        {
            var list = args.ToList();
            list.RemoveAt(0);

            var argsInString  = String.Join(" ", list);
            ExecCommandLine(argsInString);
        }

        public static void ExecCommandLine(string cmdLine)
        { 
            var args = cmdLine.Split(' ');
            if (args.Length != 5)
            {
                throw new Exception("Usage: retroify input.png output.png 64x64 black,#808080,#FF8000,white mode0");
            }

            string inputPath = args[0];
            string outputPath = args[1];
            string size = args[2];
            string paletteString = args[3];
            string cpcMode = args[4];

            // Parse size
            var parts = size.Split('x', 'X');
            uint width = uint.Parse(parts[0]);
            uint height = uint.Parse(parts[1]);

            // Parse palette colors
            var paletteColors = paletteString.Split(',')
                .Select(c => new MagickColor(c.Trim()))
                .ToArray();

            // Console.WriteLine($"Retroifying {inputPath} → {outputPath}");
            // Console.WriteLine($"Size: {width}x{height}");
            // Console.WriteLine($"Palette: {string.Join(", ", paletteColors.Select(c => c.ToShortString()))}");
            using var image = new MagickImage(inputPath);

            // Convert to grayscale
            //image.ColorSpace = ColorSpace.Gray;

            // Optional: contrast / level tuning example:
            // image.Level(0.1, 0.9);  // stretch contrast (0–1 range)

            // Resize with nearest-neighbor
            image.FilterType = FilterType.Point;
            image.Resize(width, height);

            // Create palette image (for remapping)
            using var palette = new MagickImage(MagickColors.Transparent, (uint)paletteColors.Length, 1);
            for (int i = 0; i < paletteColors.Length; i++)
                palette.Draw(new Drawables().FillColor(paletteColors[i]).Rectangle(i, 0, i + 1, 1));

            // Disable dithering and remap
            var settings = new QuantizeSettings
            {
                DitherMethod = DitherMethod.No,
                Colors = (uint)paletteColors.Length
            };

            image.Quantize(settings); // ensure image quantization uses settings
            image.Remap(palette);     // remap to palette

            if (cpcMode == "mode0")
            {
                // Halve and stretch back with loss.
                image.FilterType = FilterType.Point;

                var geo1 = new MagickGeometry(image.Width / 2, image.Height);
                geo1.IgnoreAspectRatio = true;
                image.Resize(geo1);

                var geo2 = new MagickGeometry(image.Width * 2, image.Height);
                geo2.IgnoreAspectRatio = true;
                image.Resize(geo2);
            }
            else if (cpcMode != "mode1")
            {
                throw new Exception("Amstrad CPC mode0 or mode1 expected");
            }

            image.Write(outputPath);
        }
    }
}
