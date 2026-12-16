using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Turmerik.Core.ConsoleApps;
using Turmerik.Core.TextSerialization;

namespace Turmerik.DirsPair.ConsoleApps.MkFsDirPairsSetData
{
    public interface IProgramComponent
    {
        Task RunAsync(string[] args);
        Task RunAsync(ProgramArgs pgArgs);
        ProgramArgs ParseArgs(string[] args);
    }

    public class ProgramComponent : IProgramComponent
    {
        public const string TEMP_PATH = "tp";

        private readonly IConsoleArgsParser _consoleArgsParser;
        private readonly IJsonConversion _jsonConversion;
        private readonly IMkFsDirPairsDataContainer _dataContainer;

        public ProgramComponent(
            IConsoleArgsParser consoleArgsParser,
            IJsonConversion jsonConversion,
            IMkFsDirPairsDataContainer dataContainer)
        {
            _consoleArgsParser = consoleArgsParser ?? throw new ArgumentNullException(
                nameof(consoleArgsParser));

            _jsonConversion = jsonConversion ?? throw new ArgumentNullException(
                nameof(jsonConversion));

            _dataContainer = dataContainer ?? throw new ArgumentNullException(
                nameof(dataContainer));
        }

        public async Task RunAsync(string[] args)
        {
            var pgArgs = ParseArgs(args);
            await RunAsync(pgArgs);
        }

        public async Task RunAsync(ProgramArgs pgArgs)
        {
            _dataContainer.Update((ref MkFsDirPairsDataMtbl data) =>
            {
                foreach (var propToUpdate in pgArgs.PropsToUpdate)
                {
                    Action<ProgramArgs, MkFsDirPairsDataMtbl> propHandler = propToUpdate switch
                    {
                        PropToUpdate.TempPath => SetTempPath,
                        _ => throw new InvalidOperationException($"Unknown {nameof(PropToUpdate)} value: {propToUpdate}")
                    };

                    propHandler(pgArgs, data);
                }
            });
        }

        public ProgramArgs ParseArgs(string[] args) => _consoleArgsParser.Parse<ProgramArgs>(new(args)
        {
            ArgsFactory = () => new ProgramArgs
            {
                PropsToUpdate = new List<PropToUpdate>()
            },
            ArgsBuilder = data => _consoleArgsParser.HandleArgs(
                new ConsoleArgsParseHandlerOpts<ProgramArgs>
                {
                    Data = data,
                    ThrowOnTooManyArgs = true,
                    ThrowOnUnknownFlag = true,
                    FlagHandlersArr = [
                        _consoleArgsParser.ArgsFlagOpts(data,
                            [TEMP_PATH],
                            data => {
                                data.Args.PropsToUpdate.Add(
                                    PropToUpdate.TempPath);

                                data.Args.TempPath = data.ArgFlagValue!.SingleOrDefault(
                                    ) ?? Environment.CurrentDirectory;
                            })]
                })
        }).Args;

        private void SetTempPath(ProgramArgs pgArgs, MkFsDirPairsDataMtbl data)
        {
            data.TempPath = pgArgs.TempPath;
        }
    }
}
