using System;
using System.Collections.Generic;
using System.Text;
using Turmerik.Core.LocalDeviceEnv;
using Turmerik.Core.TextSerialization;

namespace Turmerik.DirsPair.ConsoleApps.MkFsDirPairsSetData
{
    public interface IMkFsDirPairsDataContainer : IAppDataCore<MkFsDirPairsDataImmtbl, MkFsDirPairsDataMtbl>
    {
    }

    public class MkFsDirPairsDataContainer : AppDataCoreBase<MkFsDirPairsDataImmtbl, MkFsDirPairsDataMtbl>, IMkFsDirPairsDataContainer
    {
        public MkFsDirPairsDataContainer(
            IJsonConversion jsonConversion,
            IAppEnv appEnv) : base(
                jsonConversion,
                appEnv)
        {
        }

        protected override MkFsDirPairsDataMtbl GetDefaultConfigCore(
            ) => new MkFsDirPairsDataMtbl();

        protected override MkFsDirPairsDataImmtbl NormalizeConfig(
            MkFsDirPairsDataMtbl config) => new MkFsDirPairsDataImmtbl(config);

        protected override MkFsDirPairsDataMtbl SerializeConfig(
            MkFsDirPairsDataImmtbl config) => new MkFsDirPairsDataMtbl(config);
    }
}
