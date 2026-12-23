# TextureProcessingSystem (Unity)

**Namespace:** `Vortex.Unity.TextureProcessingSystem`, `Vortex.Unity.TextureProcessingSystem.Editor`
**Assembly:** `ru.vortex.unity.textureprocessing`

## Purpose

Image processing in the game and in the editor: resizing, blurring, converting a texture to a string and back.

- Downscaling: by a factor, to a width, to a height, to an envelope
- Cropping edges to sides that are multiples of 4 (required by block compression formats)
- Gaussian blur with three quality levels
- Encoding a texture to base64 (PNG or JPG)
- A texture from a string value or PNG/JPG bytes, a sprite over the whole texture
- Editor context menu commands: the same cropping and downscaling for the project's image files

All operations are extension methods.

Out of scope:

- Upscaling
- Block compression to GPU formats: done by the Unity import
- Storing images and parsing string values (`StringExtFile`, see the `Unity/Extensions` README)

## Dependencies

- `Vortex.Core.Extensions.LogicExtensions` — `StringExtFile.TryGetFile`: string value → bytes

---

## Processing — TextureExtProcessing

| Method | Description |
|--------|-------------|
| `source.Downscale(factor)` | Reduce both sides by `factor` times; `factor` is at least 1 |
| `source.DownscaleToWidth(width)` | Downscale to a width keeping the aspect ratio |
| `source.DownscaleToHeight(height)` | Downscale to a height keeping the aspect ratio |
| `source.DownscaleToEnvelope(width, height)` | Downscale until one side touches the bounds, crop the excess of the other equally on both sides. The result is exactly `width`×`height` |
| `source.CropToMultipleOf4()` | Crop edges to sides that are multiples of 4. The scale stays the same |
| `source.Blur(radius, quality = BlurQuality.Medium)` | Blur; the size stays the same |

Example for a 1920×1080 image:

| Call | Result |
|------|--------|
| `Downscale(2f)` | 960×540 |
| `DownscaleToWidth(1000)` | 1000×563 |
| `DownscaleToEnvelope(500, 500)` | 500×500: downscaled to 889×500, then 389 pixels of the width are cropped |
| `CropToMultipleOf4()` | 1920×1080, a copy: the sides are already multiples of 4 |

### Rules

- **Input** — any `Texture`, including a `RenderTexture` and a texture not readable on the CPU. It is not changed.
- **Result** — always a new readable `Texture2D` in the `RGBA32` format without mip levels, even if the size already fits. The caller destroys it. `wrapMode`, `filterMode` and the color space (sRGB or linear) match the source.
- Sizes are rounded to the nearest integer, at least 1 pixel. With an odd excess the extra pixel is cropped on the right or at the top.
- Downscaling averages all source pixels that fall into a resulting one, so no shimmering appears. Color is weighted by transparency: there is no dark fringe on transparent edges.
- Synchronous, main thread. The GPU does the work, then the result is read into memory. The read waits for the GPU: do not process large images every frame.

### Blur

- `radius` — the strength in source texture pixels: an image twice as large needs twice the radius for the same look. `0` — a copy without blur.
- `quality` (`Low`, `Medium`, `High`) — smoothness and cost. It does not affect the strength.
- A strong blur is computed on a reduced image, so the cost barely grows with the radius. A weak blur needs no reduction and the quality levels are the same: `Low` — up to radius 4, `Medium` — up to 8, `High` — up to 16.

---

## Encoding — TextureExtBase64

| Method | Description |
|--------|-------------|
| `texture.TextureToBase64(encodingRules = PNG, compress = false)` | Texture → base64 string; on an error — `LogError` and `null` |

`encodingRules` — `TextureEncodingRules`:

| Value | Format |
|-------|--------|
| `PNG` | PNG, lossless, with transparency |
| `JPEGLow` | JPG, quality 25 |
| `JPEGMedium` | JPG, quality 50 |
| `JPEGHigh` | JPG, quality 75 |
| `JPEGMax` | JPG, quality 100 |

JPG does not store transparency.

`compress` — additionally compress the bytes with GZip. `TryGetTexture` does not read such strings: unpacking is up to the caller.

The texture must be readable (`isReadable`). The result of the processing methods always is, a texture from `TryGetTexture` — only with `markNonReadable: false`.

---

## Decoding — TextureExtDecode

| Method | Description |
|--------|-------------|
| `value.TryGetTexture(out texture, out error, markNonReadable = true)` | String value → a new texture. The value is base64 of PNG/JPG bytes or an `rsfile:` file link |
| `bytes.TryGetTexture(out texture, out error, markNonReadable = true)` | PNG/JPG bytes → a new texture |
| `texture.CreateSprite()` | Sprite over the whole texture: center, 100 pixels per unit, `FullRect`. Switches the texture's `wrapMode` to `Clamp` |

- An expected failure (no data, not PNG/JPG) is `false` and a reason in `error`. The methods themselves do not log.
- `markNonReadable: true` saves memory, but the texture's pixels cannot be read on the CPU or encoded via `TextureToBase64`.
- The texture and the sprite belong to the caller. The sprite does not own the texture: destroy the sprite, then the texture.

---

## Usage

```csharp
using Vortex.Unity.TextureProcessingSystem;

// Downscale a screenshot and store it as a string
var small = screenshot.DownscaleToWidth(960);
var base64 = small.TextureToBase64(TextureEncodingRules.JPEGHigh);
Object.Destroy(small);

// Restore and show
if (base64.TryGetTexture(out var texture, out var error))
    image.sprite = texture.CreateSprite();
else
    Debug.LogError(error);

// Blurred background
var background = texture.Blur(24f, BlurQuality.Low);
```

---

## Editor

Commands for images selected in the Project window: right click → **Vortex → Textures**.

| Command | Action |
|---------|--------|
| `Crop to Multiple of 4` | Crop edges to sides that are multiples of 4 |
| `Downscale ×2` | Reduce 2 times |
| `Downscale ×4` | Reduce 4 times |
| `Resize to…` | Downscale to a width, a height or an envelope; the mode and the numbers are set in the window |

A command opens a window with a list: which files will change and to what size, which are skipped and why. Files are rewritten only after the "Перезаписать" (rewrite) button.

**Rewriting cannot be undone in Unity** — the source files must be under version control.

- The PNG or JPG file itself is changed, in its own format. JPG is written with quality 95: every rewrite adds losses. A PNG without transparency stays without it.
- The size is taken from the file, not after the import: `Max Size` does not affect it.
- When a sprite is downscaled, its `Pixels Per Unit` changes together with the scale: the size in the scene stays the same. Cropping edges does not change `Pixels Per Unit`.
- Folders in the selection are not expanded. The commands are available if at least one PNG or JPG file is selected.

A file is skipped if:

- its format is neither PNG nor JPG;
- the sprite is sliced into several (`Multiple`) or has 9-slice borders: after a size change the markup would point to the wrong place;
- it is a Spine atlas page: an `.atlas` or `.atlas.txt` file that names it lies next to it;
- the image is smaller than the requested size, or, for cropping, has a side shorter than 4 pixels.

---

## Architecture

```
TextureProcessingSystem/
├── Processing/
│   ├── TextureExtProcessing.cs     — public processing methods, parameter checks
│   ├── ResizePlan.cs               — computing the resulting size and the cropped area
│   ├── TextureProcessor.cs         — GPU passes, reading the result
│   └── BlurQuality.cs
├── Encoding/
│   ├── TextureExtBase64.cs         — texture → base64
│   ├── TextureExtDecode.cs         — string or bytes → texture, sprite
│   └── TextureEncodingRules.cs
├── Editor/                         — under #if UNITY_EDITOR, in the same assembly
│   ├── TextureProcessingMenu.cs    — context menu commands
│   ├── TextureProcessingWindow.cs  — confirmation and parameters
│   ├── TextureFile.cs              — whether a file may be changed and why not
│   └── TextureFileRewriter.cs      — rewriting a file
└── Resources/
    └── VortexTextureProcessing.shader
```

The size is computed by the same `ResizePlan` in the game and in the editor, so the results match.

The shader lies in `Resources` and gets into the build by itself: there is no need to add it to Always Included Shaders.

---

## Edge cases

| Situation | Behavior |
|-----------|----------|
| `source == null` in the processing methods | `ArgumentNullException` |
| The target is larger than the source size or less than 1 | `ArgumentException` |
| `Downscale` with a factor below 1, infinite or `NaN` | `ArgumentException` |
| `Blur` with a negative or infinite radius or `NaN` | `ArgumentException` |
| `CropToMultipleOf4` with a side shorter than 4 pixels | `ArgumentException` |
| The size already fits | A new copy of the texture |
| The shader is not found in `Resources` | `InvalidOperationException` |
| `TextureToBase64` for a non-readable or missing texture | `LogError`, returns `null` |
| `TryGetTexture` for corrupted data | `false`, the reason in `error`, the created texture is destroyed |
| `TryGetTexture` for a GZip-compressed string | `false`: the data is not PNG/JPG |
| The editor window is open during a script reload | It closes, files are not changed |
| An error while rewriting one of the files | An exception: the previous files are already rewritten, the following ones are untouched |
