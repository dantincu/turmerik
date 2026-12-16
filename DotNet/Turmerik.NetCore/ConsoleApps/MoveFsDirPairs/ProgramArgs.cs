using System;
using System.Collections.Generic;
using System.Text;
using Turmerik.Core.LocalDeviceEnv;
using Turmerik.Core.TextParsing.IndexesFilter;

namespace Turmerik.NetCore.ConsoleApps.MoveFsDirPairs
{
    public class ProgramArgs
    {
        public ProgramArgs()
        {
        }

        public ProgramArgs(ProgramArgs src)
        {
            WorkDir = src.WorkDir;
            LocalDevicePathsMap = src.LocalDevicePathsMap;
            SrcFromSections = src.SrcFromSections;
            SrcSectionRank = src.SrcSectionRank;
            IdxesUpdateMappings = src.IdxesUpdateMappings?.ToList()!;
        }

        public string WorkDir { get; set; }
        public LocalDevicePathMacrosMapMtbl LocalDevicePathsMap { get; set; }
        public bool? SrcFromSections { get; set; }
        public string? SrcSectionRank { get; set; }
        public List<IdxesUpdateMapping> IdxesUpdateMappings { get; set; }
        public string SrcPath { get; set; }
        public string DestnPath { get; set; }
        public string OverriddenDestnPath { get; set; }
    }
}
