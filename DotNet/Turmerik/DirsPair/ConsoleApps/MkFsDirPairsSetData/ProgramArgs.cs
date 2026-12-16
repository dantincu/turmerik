using System;
using System.Collections.Generic;
using System.Text;

namespace Turmerik.DirsPair.ConsoleApps.MkFsDirPairsSetData
{
    public enum PropToUpdate
    {
        None = 0,
        TempPath = 1
    }

    public class ProgramArgs
    {
        public List<PropToUpdate> PropsToUpdate { get; set; }
        public string TempPath { get; set; }
    }
}
