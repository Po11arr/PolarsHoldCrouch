using System;
using System.IO;
using System.Xml;
using VRage.FileSystem;

namespace PolarsHoldCrouch;

public enum CrouchMode
{
    // Crouch while the Crouch control is held, stand up when it is released.
    Hold,

    // Vanilla: each press of the Crouch control switches between crouching and standing.
    Toggle,

    // A short tap toggles like vanilla, a longer press crouches only while held.
    Hybrid,
}

// Settings, saved as XML in <game user data>\Storage\PolarsHoldCrouch.cfg.
// A missing file is created with the defaults. A file that isn't valid is replaced with them.
//
// Read and written with XmlDocument, not XmlSerializer. Pulsar names a PluginHub build after
// its FriendlyName ("Polar's Hold Crouch-..."). On .NET Framework, XmlSerializer looks for a
// pre-generated "<assembly name>.XmlSerializers" assembly, and the apostrophe makes that name
// invalid (FileLoadException 0x80131047), which disabled the plugin in 1.2.1.
// The file format is unchanged, so existing config files still load.
public class Config
{
    private const string FileName = "PolarsHoldCrouch.cfg";
    private const string RootName = "Config";
    private const string ModeName = "Mode";

    public CrouchMode Mode { get; set; } = CrouchMode.Hybrid;

    internal static Config Load()
    {
        try
        {
            return LoadOrCreate();
        }
        catch (Exception e)
        {
            // Settings must never stop the plugin: run on the defaults for this session.
            Plugin.Log($"Could not load the settings, using the defaults: {e.Message}");
            return new Config();
        }
    }

    private static Config LoadOrCreate()
    {
        var path = GetPath();
        if (path == null)
        {
            Plugin.Log("Game user data folder is not available, using the default settings");
            return new Config();
        }

        if (File.Exists(path))
        {
            try
            {
                var loaded = Read(path, out var problem);
                if (loaded != null)
                    return loaded;

                Plugin.Log($"{path} is not valid, replacing it with the default settings: {problem}");
            }
            catch (XmlException e)
            {
                // Empty file or not XML.
                Plugin.Log($"{path} is not valid, replacing it with the default settings: {e.Message}");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // Can't be read right now: use the defaults for this session and leave the file alone.
                Plugin.Log($"Could not read {path}, using the default settings: {e.Message}");
                return new Config();
            }
        }

        var defaults = new Config();
        defaults.Save(path);
        return defaults;
    }

    // Returns null with a reason when the file holds no usable settings.
    // A missing Mode element keeps the default, as the 1.2.1 loader did.
    private static Config Read(string path, out string problem)
    {
        problem = null;
        var document = new XmlDocument { XmlResolver = null };
        document.Load(path);
        var root = document.DocumentElement;

        if (root == null || root.LocalName != RootName)
        {
            problem = $"the root element is not <{RootName}>";
            return null;
        }

        var nil = root.GetAttribute("nil", "http://www.w3.org/2001/XMLSchema-instance");
        if (nil.Trim() == "true")
        {
            problem = "it holds no settings";
            return null;
        }

        var config = new Config();
        var modeElement = root[ModeName];
        if (modeElement == null)
            return config;

        // Exact, case-sensitive names only, as the 1.2.1 loader accepted. Numbers are rejected.
        var text = modeElement.InnerText.Trim();
        if (!Enum.IsDefined(typeof(CrouchMode), text))
        {
            problem = $"unknown {ModeName} value '{text}'";
            return null;
        }

        config.Mode = (CrouchMode)Enum.Parse(typeof(CrouchMode), text);
        return config;
    }

    internal void Save()
    {
        var path = GetPath();
        if (path != null)
            Save(path);
    }

    private void Save(string path)
    {
        var temp = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            // Write a temporary file first, so an interrupted save never leaves a half-written config.
            var settings = new XmlWriterSettings { Indent = true };
            using (var writer = XmlWriter.Create(temp, settings))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement(RootName);
                writer.WriteElementString(ModeName, Mode.ToString());
                writer.WriteEndElement();
                writer.WriteEndDocument();
            }

            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Plugin.Log($"Could not save {path}: {e.Message}");
        }
    }

    private static string GetPath()
    {
        // UserDataPath throws until the game has set up its file system.
        if (!MyFileSystem.IsInitialized)
            return null;

        var userData = MyFileSystem.UserDataPath;
        return string.IsNullOrEmpty(userData) ? null : Path.Combine(userData, "Storage", FileName);
    }
}
