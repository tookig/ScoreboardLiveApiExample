using System;
using System.IO;
using System.Runtime.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json;

namespace ScoreboardLiveApi {
  /// <summary>
  /// File handling shared by the key stores. Key stores are saved as json. Files written by older
  /// versions of this library used the BinaryFormatter; those can still be read as long as the
  /// runtime supports it (.NET 8 and older), and are converted to json the next time they are saved.
  /// </summary>
  internal static class KeyStoreFile {
    private static readonly JsonSerializerOptions s_jsonOptions = new() {
      WriteIndented = true
    };

    /// <summary>
    /// Check if a file is a json key store file. Legacy binary files start with a zero byte,
    /// json files with an opening brace.
    /// </summary>
    public static bool IsJson(string filename) {
      using FileStream stream = new(filename, FileMode.Open, FileAccess.Read);
      int b;
      while ((b = stream.ReadByte()) != -1) {
        // Skip an UTF-8 byte order mark and any whitespace
        if (b == 0xEF || b == 0xBB || b == 0xBF || b == ' ' || b == '\t' || b == '\r' || b == '\n') continue;
        return b == '{';
      }
      return false;
    }

    public static T ReadJson<T>(string filename) where T : class {
      T? data;
      try {
        data = JsonSerializer.Deserialize<T>(File.ReadAllText(filename, Encoding.UTF8), s_jsonOptions);
      } catch (JsonException e) {
        throw new InvalidDataException(string.Format("The key store file {0} is not a valid key store file.", filename), e);
      }
      return data ?? throw new InvalidDataException(string.Format("The key store file {0} is empty.", filename));
    }

    /// <summary>
    /// Write the json to a temporary file first and then replace the real file, so that a crash
    /// while saving can't leave a half written key store behind.
    /// </summary>
    public static void WriteJson<T>(string filename, T data) {
      string tempFile = filename + ".tmp";
      File.WriteAllText(tempFile, JsonSerializer.Serialize(data, s_jsonOptions), Encoding.UTF8);
      File.Move(tempFile, filename, true);
    }

    /// <summary>
    /// This library's assembly used to be named ScoreboardApiLib, and that name is stored in the old
    /// key store files. This binder points those references to the current assembly.
    /// </summary>
    private class LegacyBinder : SerializationBinder {
      private const string c_oldAssemblyName = "ScoreboardApiLib";
      private static readonly Regex s_oldAssemblyReference = new(c_oldAssemblyName + @", Version=[^,\]]+, Culture=[^,\]]+, PublicKeyToken=[^,\]]+");

      public override Type? BindToType(string assemblyName, string typeName) {
        if (!assemblyName.Contains(c_oldAssemblyName) && !typeName.Contains(c_oldAssemblyName)) {
          return null; // Use the default binding
        }
        string currentAssembly = typeof(KeyStoreFile).Assembly.FullName ?? string.Empty;
        // Generic types (like a list of devices) have the assembly of their type arguments in the type name
        typeName = s_oldAssemblyReference.Replace(typeName, currentAssembly);
        if (assemblyName.StartsWith(c_oldAssemblyName + ",")) {
          assemblyName = currentAssembly;
        }
        return Type.GetType(string.Format("{0}, {1}", typeName, assemblyName));
      }
    }

    /// <summary>
    /// Read a key store file written by an older version of this library.
    /// </summary>
    public static T ReadLegacy<T>(string filename) where T : class {
      try {
        using FileStream stream = new(filename, FileMode.Open, FileAccess.Read);
#pragma warning disable SYSLIB0011 // Type or member is obsolete
        System.Runtime.Serialization.Formatters.Binary.BinaryFormatter formatter = new() {
          Binder = new LegacyBinder()
        };
        return (T)formatter.Deserialize(stream);
#pragma warning restore SYSLIB0011 // Type or member is obsolete
      } catch (NotSupportedException e) {
        // The BinaryFormatter is disabled or removed (.NET 9 and later)
        throw new InvalidDataException(string.Format(
          "The key store file {0} is saved in an old format that can no longer be read. The devices need to be registered again.", filename), e);
      } catch (Exception e) when (e is not IOException) {
        throw new InvalidDataException(string.Format("The key store file {0} is not a valid key store file.", filename), e);
      }
    }
  }
}
