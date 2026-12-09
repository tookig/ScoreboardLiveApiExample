using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.IO;
using System.Text.Json.Serialization;

namespace ScoreboardLiveApi {
  /// <summary>
  /// Keystore able to store devices for a single web site.
  /// 
  /// The key store is saved as json. Files saved by older versions of this library (using the BinaryFormatter)
  /// can still be loaded on runtimes that support it, and are converted to json the next time they are saved.
  /// </summary>
  [Serializable]
  public class LocalKeyStore: IKeyStore {
    private readonly List<Device> m_devices;

    public LocalKeyStore() {
      m_devices = [];
    }

    public Device? Get(int unitId) {
      return m_devices.Find(device => device.UnitID == unitId);
    }

    public void Set(Device device) {
      if (device == null) throw new ArgumentNullException(nameof(device), "Device reference cannot be null");
      m_devices.RemoveAll(savedDevice => device.UnitID == savedDevice.UnitID);
      m_devices.Add(device);
    }

    public void Remove(Device device) {
      m_devices.RemoveAll(savedDevice => device.UnitID == savedDevice.UnitID);
    }

    public void Save(string filename) {
      KeyStoreFile.WriteJson(filename, new FileData() { Version = c_jsonVersion, Devices = m_devices });
    }

    public static LocalKeyStore Load(string filename) {
      if (!File.Exists(filename)) {
        return new LocalKeyStore();
      }
      if (!KeyStoreFile.IsJson(filename)) {
        return KeyStoreFile.ReadLegacy<LocalKeyStore>(filename);
      }
      LocalKeyStore store = new();
      store.m_devices.AddRange(KeyStoreFile.ReadJson<FileData>(filename).Devices ?? []);
      return store;
    }

    #region Json file format
    private const int c_jsonVersion = 2;

    private class FileData {
      [JsonPropertyName("version")]
      public int Version { get; set; }

      [JsonPropertyName("devices")]
      public List<Device>? Devices { get; set; }
    }
    #endregion

    #region Legacy serialization (only used to read files saved by older versions)
    private const int c_version = 1;
    private const string c_id_version = "Settings.version";
    private const string c_id_devices = "Settings.devices";

#pragma warning disable IDE0060 // Remove unused parameter - needed for ISerializable
    protected LocalKeyStore(SerializationInfo info, StreamingContext context) {
      m_devices = info.GetValue(c_id_devices, typeof(List<Device>)) as List<Device> ?? [];
    }
#pragma warning restore IDE0060 // Remove unused parameter

#pragma warning disable IDE0060 // Remove unused parameter - needed for ISerializable
    public void GetObjectData(SerializationInfo info, StreamingContext context) {
      info.AddValue(c_id_version, c_version);
      info.AddValue(c_id_devices, m_devices);
    }
#pragma warning restore IDE0060 // Remove unused parameter

    #endregion
  }
}
