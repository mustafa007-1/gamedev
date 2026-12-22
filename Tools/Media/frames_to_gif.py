"""Turns the frames written by the Gameplay Recorder (Tools > Media > Record Gameplay Frames) into the README's GIF.

    python Tools/Media/frames_to_gif.py Logs/GameplayFrames docs/gameplay.gif --width 600 --fps 15

Needs Pillow. Each frame gets its own palette without dithering, which suits the flat, toon-shaded look and keeps the
file small.
"""
import argparse
import glob
import os
import sys

from PIL import Image


def load_frames(folder, width, step):
    paths = sorted(glob.glob(os.path.join(folder, "frame_*.png")))[::step]
    if not paths:
        sys.exit("No frame_*.png files in " + folder)
    frames = []
    for path in paths:
        with Image.open(path) as image:
            rgb = image.convert("RGB")
            height = round(rgb.height * width / rgb.width)
            frames.append(rgb.resize((width, height), Image.LANCZOS)
                          .quantize(colors=128, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE))
    return frames


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("frames", help="folder holding frame_0000.png, frame_0001.png, ...")
    parser.add_argument("output", help="the GIF to write")
    parser.add_argument("--width", type=int, default=600, help="width of the GIF in pixels (default 600)")
    parser.add_argument("--fps", type=int, default=15, help="frame rate the frames were recorded at (default 15)")
    parser.add_argument("--step", type=int, default=1, help="keep every n-th frame (default 1: all)")
    args = parser.parse_args()
    if args.width <= 0 or args.fps <= 0 or args.step <= 0:
        sys.exit("--width, --fps and --step must be positive")

    frames = load_frames(args.frames, args.width, args.step)
    os.makedirs(os.path.dirname(args.output) or ".", exist_ok=True)
    duration = round(1000 * args.step / args.fps)
    frames[0].save(args.output, save_all=True, append_images=frames[1:], duration=duration, loop=0,
                   optimize=True, disposal=1)
    print("%s: %d frames, %d x %d, %.1f MB" % (args.output, len(frames), frames[0].width, frames[0].height,
                                               os.path.getsize(args.output) / 1e6))


if __name__ == "__main__":
    main()
