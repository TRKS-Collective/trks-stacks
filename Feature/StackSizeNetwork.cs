using System;
using System.Collections.Generic;
using ProtoBuf;
using Vintagestory.API.Common;

namespace TrksStacks.Feature;

/// <summary>Messages between the server and players who installed the mod. Others never receive any.</summary>
public static class StackSizeNetwork
{
    public const string ChannelName = "trksstacks";

    // Order matters, it has to be the same on both sides.
    public static readonly Type[] MessageTypes = { typeof(OpenRequest), typeof(SettingsMessage), typeof(ChangeRequest), typeof(ChangeReply), typeof(OpenWindow) };
}

/// <summary>Client to server, once after joining: "I have the mod, send me the settings."</summary>
[ProtoContract]
public class OpenRequest
{
}

/// <summary>Server to client: the current settings, after joining and after every change.</summary>
[ProtoContract]
public class SettingsMessage
{
    [ProtoMember(1)] public double Multiplier { get; set; }
    [ProtoMember(2)] public List<string> Codes { get; set; } = new();
    [ProtoMember(3, IsPacked = true)] public List<int> Sizes { get; set; } = new();

    /// <summary>Text key that explains why this player cannot change anything, or empty if they can.</summary>
    [ProtoMember(4)] public string ReadOnlyReason { get; set; } = "";

    /// <summary>Only filled in the first message, these never change while the server runs.</summary>
    [ProtoMember(5, IsPacked = true)] public int[]? OriginalBlockSizes { get; set; }
    [ProtoMember(6, IsPacked = true)] public int[]? OriginalItemSizes { get; set; }

    /// <summary>State of the switch for update notifications, or null if the server does not offer it.</summary>
    [ProtoMember(7)] public bool? UpdateNotifications { get; set; }

    /// <summary>Commands of the mod without the slash, they also work with a dot in the chat.</summary>
    [ProtoMember(8)] public List<string> Commands { get; set; } = new();
}

public enum StackSizeChange
{
    SetMultiplier = 1,
    SetSize = 2,
    RemoveSize = 3,
    SetUpdateNotifications = 4
}

/// <summary>Client to server: one change. The server checks the permission and the values.</summary>
[ProtoContract]
public class ChangeRequest
{
    [ProtoMember(1)] public StackSizeChange Change { get; set; }
    [ProtoMember(2)] public string Code { get; set; } = "";
    [ProtoMember(3)] public int Size { get; set; }
    [ProtoMember(4)] public double Multiplier { get; set; }
    [ProtoMember(5)] public bool Enabled { get; set; }
}

/// <summary>Server to client: result of a change. The text is a key in the language files.</summary>
[ProtoContract]
public class ChangeReply
{
    [ProtoMember(1)] public bool Success { get; set; }
    [ProtoMember(2)] public string TextKey { get; set; } = "";
    [ProtoMember(3)] public int AffectedCount { get; set; }
}

/// <summary>Server to client: the player typed /stacks, show the window.</summary>
[ProtoContract]
public class OpenWindow
{
}
