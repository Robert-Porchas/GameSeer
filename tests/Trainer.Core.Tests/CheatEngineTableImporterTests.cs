using System.Text;
using Trainer.Core.Cheats;
using Trainer.Core.Models;
using Trainer.Core.Profiles;

namespace Trainer.Core.Tests;

public sealed class CheatEngineTableImporterTests
{
    [Theory]
    [InlineData("Byte", "", MemoryValueType.Byte)]
    [InlineData("Byte", "1", MemoryValueType.SByte)]
    [InlineData("2 Bytes", "0", MemoryValueType.UInt16)]
    [InlineData("2 Bytes", "1", MemoryValueType.Int16)]
    [InlineData("4 Bytes", "", MemoryValueType.UInt32)]
    [InlineData("4 Bytes", "1", MemoryValueType.Int32)]
    [InlineData("8 Bytes", "0", MemoryValueType.UInt64)]
    [InlineData("8 Bytes", "1", MemoryValueType.Int64)]
    [InlineData("Float", "", MemoryValueType.Float32)]
    [InlineData("Double", "", MemoryValueType.Float64)]
    public void ImportsSupportedTypesAsUnverifiedSetDrafts(string type, string signed, MemoryValueType expected)
    {
        var result = Read($"""
            <CheatTable CheatEngineTableVersion="45">
              <CheatEntries>
                <CheatEntry>
                  <ID>12</ID>
                  <Description>"Crédit"</Description>
                  <LastState Value="1200" RealAddress="1234ABCD" Activated="1"/>
                  <ShowAsSigned>{signed}</ShowAsSigned>
                  <VariableType>{type}</VariableType>
                  <Address>"Fixture.exe"+ABC</Address>
                  <Hotkeys><Hotkey><Action>Toggle Activation</Action></Hotkey></Hotkeys>
                </CheatEntry>
              </CheatEntries>
            </CheatTable>
            """, Encoding.Unicode);

        var cheat = Assert.Single(result.Cheats);
        Assert.Equal("Crédit", cheat.Name);
        Assert.Matches("^[a-z0-9]+(-[a-z0-9]+)*$", cheat.Id);
        Assert.Equal(CheatKind.Set, cheat.Kind);
        Assert.Equal(expected, cheat.ValueType);
        Assert.Equal("0", cheat.Value);
        Assert.False(cheat.Verified);
        Assert.Null(cheat.Hotkey);
        Assert.Null(cheat.FreezeIntervalMs);
        Assert.Equal("Fixture.exe", cheat.Address.Module);
        Assert.Equal(0xABC, cheat.Address.RootOffset);
        Assert.Empty(cheat.Address.Offsets);
        Assert.Empty(result.Skipped);
    }

    [Fact]
    public void ReversesOffsetsFromCheatEngineStorageOrder()
    {
        var result = Read(Wrap(Entry("\"Fixture State.dll\"+0xABC", """
            <Offsets><Offset>-0x14</Offset><Offset>FFFFFFFF</Offset><Offset>20</Offset></Offsets>
            """)));

        var cheat = Assert.Single(result.Cheats);
        Assert.Equal("Fixture State.dll", cheat.Address.Module);
        Assert.Equal(0xABC, cheat.Address.RootOffset);
        Assert.Equal([0x20, -1, -0x14], cheat.Address.Offsets);
    }

    [Fact]
    public void ImportsIndependentGroupChildrenAndReportsScriptsCodeAndRelativeRows()
    {
        var result = Read("""
            <CheatTable>
              <CheatEntries>
                <CheatEntry>
                  <Description>"Group"</Description><GroupHeader>1</GroupHeader>
                  <CheatEntries>
                    <CheatEntry>
                      <ID>1</ID><Description>"Gold"</Description>
                      <VariableType>4 Bytes</VariableType><Address>"Fixture.exe"</Address>
                    </CheatEntry>
                    <CheatEntry>
                      <ID>1</ID><Description>"Gold"</Description>
                      <VariableType>4 Bytes</VariableType><Address>Fixture.exe+24</Address>
                    </CheatEntry>
                    <CheatEntry>
                      <Description>"Relative"</Description>
                      <VariableType>4 Bytes</VariableType><Address>+24</Address>
                    </CheatEntry>
                  </CheatEntries>
                </CheatEntry>
                <CheatEntry>
                  <Description>"Script row"</Description>
                  <VariableType>Auto Assembler Script</VariableType><AssemblerScript>ignored</AssemblerScript>
                </CheatEntry>
              </CheatEntries>
              <CheatCodes><CodeEntry><Description>Code row</Description></CodeEntry></CheatCodes>
              <LuaScript>ignored</LuaScript>
            </CheatTable>
            """);

        Assert.Equal(2, result.Cheats.Count);
        Assert.Equal(2, result.Cheats.Select(cheat => cheat.Id).Distinct().Count());
        Assert.Equal(new long?[] { 0, 0x24 }, result.Cheats.Select(cheat => cheat.Address.RootOffset));
        Assert.Equal(4, result.Skipped.Count);
        Assert.Contains(result.Skipped, message => message.StartsWith("Relative", StringComparison.Ordinal));
        Assert.Contains(result.Skipped, message => message.StartsWith("Script row", StringComparison.Ordinal));
        Assert.Contains(result.Skipped, message => message.StartsWith("Code row", StringComparison.Ordinal));
        Assert.Contains(result.Skipped, message => message.StartsWith("Table Lua script", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("00401234", "", "module filename")]
    [InlineData("", "<LastState RealAddress=\"00401234\" />", "module filename")]
    [InlineData("Fixture.exe+200+10", "", "module filename")]
    [InlineData("Fixture.exe+RegisteredSymbol", "", "module filename")]
    [InlineData("Fixture.exe-Fixture.dll", "", "module filename")]
    [InlineData("[Fixture.exe+20]", "", "module filename")]
    [InlineData("Fixture.exe+4", "<Offsets><Offset>address+2</Offset></Offsets>", "offset 1")]
    [InlineData("Fixture.exe+4", "<Offsets><Offset>100000000</Offset></Offsets>", "offset 1")]
    [InlineData("Fixture.exe+4", "<Offsets><Offset>-80000001</Offset></Offsets>", "offset 1")]
    [InlineData("Fixture.exe+4", "<Offsets><Offset><Number>4</Number></Offset></Offsets>", "offset 1")]
    [InlineData("Fixture.exe+4", "<Offsets />", "invalid pointer offset list")]
    [InlineData("Fixture.exe+4", "<CustomType>Fixture</CustomType>", "variable type")]
    public void SkipsInvalidRows(string address, string extraFields, string expectedReason)
    {
        var result = Read(Wrap(Entry(address, extraFields)));

        Assert.Empty(result.Cheats);
        Assert.Contains(expectedReason, Assert.Single(result.Skipped));
    }

    [Fact]
    public void EnforcesProfileEntryAndPointerLimits()
    {
        var valid = string.Concat(Enumerable.Repeat(Entry("Fixture.exe+4"), 129));
        var offsets = string.Concat(Enumerable.Repeat("<Offset>10</Offset>", 17));
        var result = Read(Wrap(valid + Entry("Fixture.exe+8", $"<Offsets>{offsets}</Offsets>")));

        Assert.Equal(128, result.Cheats.Count);
        Assert.Equal(2, result.Skipped.Count);
        Assert.Contains(result.Skipped, message => message.Contains("128", StringComparison.Ordinal));
        Assert.Contains(result.Skipped, message => message.Contains("16", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("<Other />", "CheatTable")]
    [InlineData("<CheatTable><CheatEntries></CheatTable>", "Invalid Cheat Engine XML")]
    [InlineData("""<!DOCTYPE CheatTable SYSTEM "file:///fixture.xml"><CheatTable />""", "Invalid Cheat Engine XML")]
    public void RejectsInvalidDocuments(string xml, string expectedMessage)
    {
        var error = Assert.Throws<TrainerException>(() => Read(xml));
        Assert.Contains(expectedMessage, error.Message);
    }

    [Fact]
    public void RejectsOversizedAndDeepDocuments()
    {
        var oversized = "<CheatTable>" + new string(' ', 4 * 1024 * 1024) + "</CheatTable>";
        var deep = "<CheatTable>" + string.Concat(Enumerable.Repeat("<Node>", 40))
            + string.Concat(Enumerable.Repeat("</Node>", 40)) + "</CheatTable>";

        Assert.Contains("4 MiB", Assert.Throws<TrainerException>(() => Read(oversized)).Message);
        Assert.Contains("depth", Assert.Throws<TrainerException>(() => Read(deep)).Message);
    }

    [Fact]
    public void HonorsCancellationBeforeOpeningTheTable()
    {
        Assert.Throws<OperationCanceledException>(() =>
            CheatEngineTableImporter.Read("missing.ct", new CancellationToken(canceled: true)));
    }

    private static string Entry(string address, string extraFields = "") =>
        $"<CheatEntry><VariableType>4 Bytes</VariableType><Address>{address}</Address>{extraFields}</CheatEntry>";

    private static string Wrap(string entries) => $"<CheatTable><CheatEntries>{entries}</CheatEntries></CheatTable>";

    private static CheatEngineImportResult Read(string xml, Encoding? encoding = null)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, xml, encoding ?? Encoding.UTF8);
            return CheatEngineTableImporter.Read(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
