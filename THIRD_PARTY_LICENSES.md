# Third-party code

All libraries below are MIT licensed. Their sources are in the `src/Lib/` folder together with their license files.

| Library | Author | Used for | Source | License file |
|---|---|---|---|---|
| RE4-UHD-BIN-TPL-TOOLS (BIN/TPL read & write code) | JADERLINK | reading and writing RE4 UHD BIN and TPL | https://github.com/JADERLINK | `src/Lib/LICENSE_JADERLINK_MIT.txt` |
| SimpleEndianBinaryIO (as shipped in JADERLINK's tools) | JADERLINK | endian-aware binary reader/writer | `src/Lib/SimpleEndianBinaryIO` | `src/Lib/SimpleEndianBinaryIO/LICENSE.md` |
| TGASharpLib | Alex Green | reading `.tga` textures | https://github.com/ALEXGREENALEX/TGASharpLib | `src/Lib/TGASharpLib/LICENSE_TGASharpLib.txt` |
| DDSReaderSharp | Alex Green | reading `.dds` textures | https://github.com/ALEXGREENALEX/DDSReaderSharp | `src/Lib/DDSReaderSharp/LICENSE_DDSReaderSharp.txt` |
| DDSReader.java (original of DDSReaderSharp) | Kenji Sasaki | - | https://github.com/npedotnet/DDSReader | `src/Lib/DDSReaderSharp/LICENSE_DDSReader_java.txt` |

RE4 / Resident Evil 4 is a trademark of Capcom. This project is a fan-made modding tool and contains no game files.


---
ObjPoser (`src/ObjPoser`) uses the same TGASharpLib and DDSReaderSharp copies from `src/Lib/` (see `ObjPoser/THIRD_PARTY_NOTICES.md`).
