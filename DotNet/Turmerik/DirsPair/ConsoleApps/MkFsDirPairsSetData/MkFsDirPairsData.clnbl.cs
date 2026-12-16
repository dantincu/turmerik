using System;
using System.Collections.Generic;
using System.Text;

namespace Turmerik.DirsPair.ConsoleApps.MkFsDirPairsSetData
{
    public interface IMkFsDirPairsData
    {
        string TempPath { get; }
    }

    public static class MkFsDirPairsData
    {
        public static MkFsDirPairsDataImmtbl ToImmtbl(
            this IMkFsDirPairsData src) => new MkFsDirPairsDataImmtbl(src);

        public static MkFsDirPairsDataMtbl ToMtbl(
            this IMkFsDirPairsData src) => new MkFsDirPairsDataMtbl(src);
    }

    public class MkFsDirPairsDataImmtbl : IMkFsDirPairsData
    {
        public MkFsDirPairsDataImmtbl(IMkFsDirPairsData src)
        {
            TempPath = src.TempPath;
        }
        public string TempPath { get; }
    }

    public class MkFsDirPairsDataMtbl : IMkFsDirPairsData
    {
        public MkFsDirPairsDataMtbl()
        {
        }

        public MkFsDirPairsDataMtbl(IMkFsDirPairsData src)
        {
            TempPath = src.TempPath;
        }
        public string TempPath { get; set; }
    }
}
