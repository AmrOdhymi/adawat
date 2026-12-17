# Third-party software in Adawat

Adawat itself is licensed under the GNU General Public License v3.0 (see `LICENSE`). The Windows app is built
with .NET and installed with an Inno Setup installer. Everything below is redistributable together with Adawat
under the GPL v3.

## FFmpeg 8.1 — GPL v3

`tools\ffmpeg.exe` is the `gpl` build of FFmpeg `n8.1.3-18-g46d899d7a0` from
[BtbN/FFmpeg-Builds](https://github.com/BtbN/FFmpeg-Builds), release `autobuild-2026-10-18-13-01`. It is configured
with `--enable-gpl --enable-version3` and without nonfree components, so the binary as a whole is covered by the
[GNU GPL v3](https://www.gnu.org/licenses/gpl-3.0.html). Its license text ships next to it as
`tools\ffmpeg-LICENSE.txt`. It runs as a separate program; Adawat calls it and does not link to it.

**Corresponding source.** FFmpeg at commit `46d899d7a0` (https://github.com/FFmpeg/FFmpeg), and the build scripts
that pin every bundled library and its version at the release tag above
(https://github.com/BtbN/FFmpeg-Builds/tree/autobuild-2026-10-18-13-01). `windows/tools/fetch-ffmpeg.ps1` downloads
exactly these archives:

```
76f92392602b95351f4f057b8f6d74815e8c6947a2495c55193bd92f0ea7a2bd  ffmpeg-n8.1.3-18-g46d899d7a0-win64-gpl-8.1.zip
e3e07f7ec8589b47764ef2ba20ab336bba210e62346ef6c21cca7e584b402fb1  ffmpeg-n8.1.3-18-g46d899d7a0-winarm64-gpl-8.1.zip
```

If you received Adawat as a binary and cannot reach these addresses, open an issue in this repository and the
same sources will be provided.

## ONNX Runtime 1.20.1 — MIT

Adawat ships [ONNX Runtime](https://github.com/microsoft/onnxruntime) 1.20.1 to run the offline translation
models on the user's machine. The managed and native files are vendored under `windows\lib\OnnxRuntime`:

```
Microsoft.ML.OnnxRuntime.dll       210,488 bytes
win-x64\onnxruntime.dll         11,569,696 bytes
win-arm64\onnxruntime.dll       11,793,960 bytes
LICENSE.txt
ThirdPartyNotices.txt
```

The managed assembly and the native library for the target architecture (`win-x64` or `win-arm64`) are copied
into the app output; the license and third-party notice files ship as `Licenses\ONNX-Runtime-LICENSE.txt` and
`Licenses\ONNX-Runtime-ThirdPartyNotices.txt`. ONNX Runtime is licensed under the MIT License; `ThirdPartyNotices.txt`
lists the other components included in its builds. Copyright belongs to Microsoft Corporation and the ONNX Runtime
contributors.

## WeCantSpell.Hunspell 1.1.0 (vendored in `windows\lib\WeCantSpell.Hunspell`) — MPL 1.1 / GPL 2.0 / LGPL 2.1

Adawat's offline spell checker uses a vendored source copy of the pure C# Hunspell port
[WeCantSpell.Hunspell](https://github.com/aarondandy/WeCantSpell.Hunspell) 1.1.0 (`WeCantSpell.Hunspell.csproj`,
70 C# files and `license.txt`), compiled into the app as `WeCantSpell.Hunspell.dll`. It is a derived work of
Hunspell and is distributed under the Mozilla Public License 1.1, GNU General Public License 2.0 or GNU Lesser
General Public License 2.1 triple license; the license text ships next to the source and in the app output as
`Licenses\WeCantSpell.Hunspell-LICENSE.txt`. Copyright belongs to the Hunspell/MySpell authors and the
WeCantSpell.Hunspell contributors.

**Bundled dictionaries** (`windows\lib\Dictionaries`, copied to `Dictionaries\` in the app output; each carries its
own `license.txt`):

| Folder | Dictionary | Source | License |
| --- | --- | --- | --- |
| `ar` | Arabic (`ar_AE`) | [wooorm/dictionaries](https://github.com/wooorm/dictionaries) / Adobe Hunspell dictionaries | GPL 2.0 / LGPL 2.1 / MPL 1.1 |
| `en` | English (United States, `en_US`) | wooorm/dictionaries / OpenOffice.org Hunspell dictionaries (wordlist derived from Kevin Atkinson's Aspell list) | LGPL (wordlist) + BSD (affix file from Geoff Kuenning's Ispell) |

**Downloadable dictionaries.** The in-app dictionary manager can download 23 additional Hunspell packs
(`en-GB, fr, de, es, it, pt, pt-PT, ru, tr, nl, pl, sv, da, nb, cs, hu, ro, uk, el, he, vi, ko, fa`) on demand from
[wooorm/dictionaries](https://github.com/wooorm/dictionaries) at commit
`8cfea406b505e4d7df52d5a19bce525df98c54ab`. No extra dictionary files are bundled: each pack is fetched as
`index.aff`, `index.dic` and `license.txt` from
`https://raw.githubusercontent.com/wooorm/dictionaries/<commit>/dictionaries/<folder>/`, verified against the
pinned byte size and SHA-256 of each raw file before installation, stored under
`%LOCALAPPDATA%\Adawat\SpellCheck\Dictionaries\<id>`, and shown with its license in the manager. The per-pack
license text is stored next to the installed files; users can also import their own Hunspell `.aff/.dic` pair.

## OPUS-MT / MarianMT translation models — Apache 2.0 or CC-BY-4.0

Adawat's offline translation feature uses language models originally released by
[Helsinki-NLP as OPUS-MT](https://github.com/Helsinki-NLP/OPUS-MT) (MarianMT) and exported to int8 ONNX by
[Xenova on Hugging Face](https://huggingface.co/Xenova). **No model files are bundled with Adawat**; the user
downloads a language pack on demand, and the app stores it under
`%LOCALAPPDATA%\Adawat\Translation\Models\<pack-id>` and records the license and attribution in `installed.json`.

| Pack | Source model | License |
| --- | --- | --- |
| en-ar, ar-en, en-fr, fr-en, de-en, en-es, es-en, en-ru, tr-en | `https://huggingface.co/Xenova/opus-mt-<src>-<dst>` | Apache 2.0 |
| en-de | `https://huggingface.co/Xenova/opus-mt-en-de` | CC-BY-4.0 |
| ru-en | `https://huggingface.co/Xenova/opus-mt-ru-en` | CC-BY-4.0 |

> **Licensing note.** Following the upstream Helsinki-NLP OPUS-MT model cards, the `en-de` and `ru-en` packs are
> distributed under [CC-BY-4.0](https://creativecommons.org/licenses/by/4.0/); the other listed packs are under
> [Apache 2.0](https://www.apache.org/licenses/LICENSE-2.0). Attribution shown in the app and in `installed.json`:
> "Helsinki-NLP OPUS-MT, int8 ONNX export by Xenova". The packs contain `encoder_model_int8.onnx`,
> `decoder_model_merged_int8.onnx`, `tokenizer.json` and `config.json`. Each file has a pinned size, SHA-256 (or git
> blob SHA-1 for `tokenizer.json`) verified before installation. NLLB or other translation models are not used.

## Libraries

| Component | License | Source |
| --- | --- | --- |
| .NET runtime and WPF | MIT | https://github.com/dotnet/runtime, https://github.com/dotnet/wpf |
| Magick.NET 15 (with ImageMagick and its image libraries) | Apache 2.0 (ImageMagick License) | https://github.com/dlemstra/Magick.NET |
| PDFtoImage 5 | MIT | https://github.com/sungaila/PDFtoImage |
| PDFium (bblanchon.PDFium) | Apache 2.0 / BSD 3-Clause | https://github.com/bblanchon/pdfium-binaries |
| SkiaSharp | MIT | https://github.com/mono/SkiaSharp |
| PDFsharp 6.2.4 | MIT | https://github.com/empira/PDFsharp |
| PdfPig | Apache 2.0 | https://github.com/UglyToad/PdfPig |
| HtmlAgilityPack | MIT | https://github.com/zzzprojects/html-agility-pack |
| DocumentFormat.OpenXml | MIT | https://github.com/dotnet/Open-XML-SDK |
| ClosedXML, ClosedXML.Parser | MIT | https://github.com/ClosedXML/ClosedXML |
| ExcelNumberFormat, RBush | MIT | https://github.com/andersnm/ExcelNumberFormat, https://github.com/viceroypenguin/RBush |
| SixLabors.Fonts | Apache 2.0 | https://github.com/SixLabors/Fonts |
| ExcelDataReader | MIT | https://github.com/ExcelDataReader/ExcelDataReader |
| Markdig | BSD 2-Clause | https://github.com/xoofx/markdig |
| SharpCompress | MIT | https://github.com/adamhathcock/sharpcompress |
| QRCoder | MIT | https://github.com/codebude/QRCoder |
| ZXing.Net | Apache 2.0 | https://github.com/micjahn/ZXing.Net |
| H.NotifyIcon | MIT | https://github.com/HavenDV/H.NotifyIcon |
| ONNX Runtime 1.20.1 (vendored in `windows\lib\OnnxRuntime`) | MIT | https://github.com/microsoft/onnxruntime |
| Microsoft Edge WebView2 SDK | BSD 3-Clause | https://www.nuget.org/packages/Microsoft.Web.WebView2 |
| WinRT.Runtime (C#/WinRT) | MIT | https://github.com/microsoft/CsWinRT |
| Microsoft.Windows.SDK.NET (Windows API projection, a system library) | Windows SDK License | https://aka.ms/WinSDKLicenseURL |

The installer is made with [Inno Setup](https://jrsoftware.org/isinfo.php), whose license allows installers for
any program. Copyright for each component belongs to its authors; their full license texts are in their sources.
