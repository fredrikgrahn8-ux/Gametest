# FastNoiseLite, brought in unchanged

- Upstream: https://github.com/Auburn/FastNoiseLite, file `CSharp/FastNoiseLite.cs` (version 1.1.1 in its header)
- Commit: `785f37a9ad76e283586a379675085f2063ae03f7` (the upstream `master` on the day it was fetched)
- Fetched: 18 December 2026
- Licence: MIT, in `LICENSE` beside this file, copied from the same commit

The file is stored as `FastNoiseLite.generated.cs`. Its bytes are the upstream file's bytes, never edited:

```
sha256sum FastNoiseLite.generated.cs
605090835008f4ef58fc39cdfa15df5051a4f5575d5e01fd7d355b9f67b0160e
```

Only the name differs. A file named `*.generated.cs` is generated code to the compiler's analyzers and to
SonarCloud, so the strict build and Sonar's rules leave the third-party code alone without a change to the file or
to a locked path. A link name (`<Compile Include="FastNoiseLite.cs" Link="FastNoiseLite.generated.cs" />`) was
tried first and does not work: the analyzers judge the file by its path on disk, not its link name.

Its only call into `Math` is `Math.Sqrt`, which IEEE 754 rounds correctly, so its results are the same on every
machine. To take a newer version, copy the upstream file over this one under the same name and update the commit,
the date and the checksum here.
