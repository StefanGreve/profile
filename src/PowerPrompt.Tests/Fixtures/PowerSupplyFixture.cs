using System;
using System.IO;

namespace PowerPrompt.Tests.Fixtures;

/// <summary>
///     Writes the power supplies of the Linux power supply class into a temporary directory, so that a test needs no
///     battery.
/// </summary>
internal sealed class PowerSupplyFixture : IDisposable
{
    private PowerSupplyFixture(string root)
    {
        this.Root = root;
        this.ClassDirectory = Path.Join(root, "class");
        Directory.CreateDirectory(this.ClassDirectory);
    }

    /// <summary>
    ///     Gets the temporary directory that holds everything the fixture writes.
    /// </summary>
    internal string Root { get; }

    /// <summary>
    ///     Gets the directory that lists the power supplies, as <c>/sys/class/power_supply</c> does.
    /// </summary>
    internal string ClassDirectory { get; }

    /// <summary>
    ///     Creates a fixture without power supplies.
    /// </summary>
    /// <returns>
    ///     The fixture.
    /// </returns>
    internal static PowerSupplyFixture Create() =>
        new PowerSupplyFixture(Path.Join(Path.GetTempPath(), "powerprompt-tests", Guid.NewGuid().ToString("N")));

    /// <summary>
    ///     Writes a power supply into <see cref="ClassDirectory"/>.
    /// </summary>
    /// <param name="name">
    ///     The name of the supply, such as <c>BAT0</c>.
    /// </param>
    /// <param name="attributes">
    ///     The attributes of the supply, each written with the trailing line feed of sysfs. An attribute without a
    ///     value is not written.
    /// </param>
    /// <returns>
    ///     The fixture.
    /// </returns>
    internal PowerSupplyFixture WithSupply(string name, params (string Name, string? Value)[] attributes)
    {
        WriteAttributes(Path.Join(this.ClassDirectory, name), attributes);

        return this;
    }

    /// <summary>
    ///     Writes a power supply below <see cref="Root"/>, and links it from <see cref="ClassDirectory"/> as sysfs
    ///     links each supply of the class to its device.
    /// </summary>
    /// <param name="name">
    ///     The name of the supply, such as <c>BAT0</c>.
    /// </param>
    /// <param name="attributes">
    ///     The attributes of the supply, as <see cref="WithSupply"/> writes them.
    /// </param>
    /// <returns>
    ///     The fixture.
    /// </returns>
    internal PowerSupplyFixture WithLinkedSupply(string name, params (string Name, string? Value)[] attributes)
    {
        string device = Path.Join(this.Root, "devices", name);
        WriteAttributes(device, attributes);
        Directory.CreateSymbolicLink(Path.Join(this.ClassDirectory, name), device);

        return this;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Directory.Exists(this.Root))
        {
            Directory.Delete(this.Root, recursive: true);
        }
    }

    #region Helpers

    private static void WriteAttributes(string supply, (string Name, string? Value)[] attributes)
    {
        Directory.CreateDirectory(supply);

        foreach ((string name, string? value) in attributes)
        {
            if (value is not null)
            {
                File.WriteAllText(Path.Join(supply, name), value + "\n");
            }
        }
    }

    #endregion
}
