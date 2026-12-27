#pragma warning disable CA1720 // The member names Guid, Int64, Int32 and String are the public API required by the specification.
namespace Trysac.StronglyTypedIdsGenerator;

/// <summary>The underlying type that backs a strongly typed id.</summary>
public enum Backing
{
    /// <summary>A Guid (the default); the only backing that gets a <c>New()</c> method.</summary>
    Guid = 0,

    /// <summary>A 64-bit signed integer.</summary>
    Int64 = 1,

    /// <summary>A 32-bit signed integer.</summary>
    Int32 = 2,

    /// <summary>A non-null string compared with ordinal rules.</summary>
    String = 3,
}
