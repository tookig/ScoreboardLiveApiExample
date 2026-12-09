using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.IO;
using System.Text.Json.Serialization;

namespace ScoreboardLiveApi {
  /// <summary>
  /// Keystore able to store devices for different domains. Set the DefaultDomain property to a string identifying what domain
  /// the keystore should set and retrieve keys for. This enables the use of one key store for multiple URL's, and thus 
  /// removing the problem with identical Unit ID's being used on different websites.
  /// 
  /// The default DefaultDomain is set to 'default'.
  /// 
  /// The key store is saved as json. Files saved by older versions of this library (using the BinaryFormatter)
  /// can still be loaded on runtimes that support it, and are converted to json the next time they are saved.
  /// </summary>
  [Serializable]
  public class LocalDomainKeyStore : IKeyStore, ISerializable {
    private readonly Dictionary<string, List<Device>> m_devices = [];

    public string DefaultDomain { get; set; } = "default";

    public LocalDomainKeyStore(string defaultDomain = "default") {
      DefaultDomain = defaultDomain;
    }

    public Device? Get(int unitId) {
      return Get(unitId, DefaultDomain);
    }

    public Device? Get(int unitId, string domain) {
      if (m_devices.TryGetValue(domain, out List<Device>? domainDevices)) {
        return domainDevices.Find(device => device.UnitID == unitId);
      }
      return null;
    }

    public void Set(Device device) {
      Set(device, DefaultDomain);
    }

    public void Set(Device device, string domain) {
      ArgumentNullException.ThrowIfNull(device);
      ArgumentNullException.ThrowIfNull(domain);

      if (!m_devices.TryGetValue(domain, out List<Device>? domainDevices)) {
        domainDevices = [];
        m_devices.Add(domain, domainDevices);
      }

      domainDevices.RemoveAll(savedDevice => device.UnitID == savedDevice.UnitID);
      domainDevices.Add(device);
    }

    public void Remove(Device device) {
      Remove(device, DefaultDomain);
    }

    public void Remove(Device device, string domain) {
      if (m_devices.TryGetValue(domain, out List<Device>? domainDevices)) {
        domainDevices.RemoveAll(savedDevice => device.UnitID == savedDevice.UnitID);
      }
    }

    public void Save(string filename) {
      KeyStoreFile.WriteJson(filename, new FileData() { Version = c_jsonVersion, Devices = m_devices });
    }

    public static LocalDomainKeyStore Load(string filename) {
      if (!File.Exists(filename)) {
        return new LocalDomainKeyStore();
      }
      if (!KeyStoreFile.IsJson(filename)) {
        return KeyStoreFile.ReadLegacy<LocalDomainKeyStore>(filename);
      }
      LocalDomainKeyStore store = new();
      foreach (KeyValuePair<string, List<Device>> domain in KeyStoreFile.ReadJson<FileData>(filename).Devices ?? []) {
        store.m_devices[domain.Key] = domain.Value ?? [];
      }
      return store;
    }

    #region Json file format
    private const int c_jsonVersion = 3;

    private class FileData {
      [JsonPropertyName("version")]
      public int Version { get; set; }

      // Devices by domain
      [JsonPropertyName("devices")]
      public Dictionary<string, List<Device>>? Devices { get; set; }
    }
    #endregion

    #region Legacy serialization (only used to read files saved by older versions)
    private const int c_version = 2;
    private const string c_id_version = "Settings.version";
    private const string c_id_devices = "Settings.devices";

    protected LocalDomainKeyStore(SerializationInfo info, StreamingContext context) {
      m_devices = (info.GetValue(c_id_devices, typeof(Dictionary<string, List<Device>>)) as Dictionary<string, List<Device>>) ?? [];
    }

    public void GetObjectData(SerializationInfo info, StreamingContext context) {
      info.AddValue(c_id_version, c_version);
      info.AddValue(c_id_devices, m_devices);
    }
    #endregion
  }
}
