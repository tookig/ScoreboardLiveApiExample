using ScoreboardLiveApi;
using System.Text.Json;

namespace ScoreboardApiTest {
  [TestClass]
  public class TestKeyStore {
    private string m_file = string.Empty;

    [TestInitialize]
    public void Init() {
      m_file = Path.Combine(Path.GetTempPath(), "sbl-keystore-test-" + Guid.NewGuid().ToString("n") + ".bin");
    }

    [TestCleanup]
    public void Cleanup() {
      File.Delete(m_file);
      File.Delete(m_file + ".tmp");
    }

    // Create a device the same way it is created from a server response
    private static Device MakeDevice(int unit, string code) {
      string json = "{\"activationCode\":\"" + code + "\",\"clientToken\":\"client-" + code + "\",\"serverToken\":\"server-" + code +
                    "\",\"unit\":\"" + unit + "\",\"expiresAt\":\"2036-01-31 10:20:30\"}";
      return JsonSerializer.Deserialize<Device>(json) ?? throw new Exception("Could not create device");
    }

    private static void AssertDevice(Device? device, int unit, string code) {
      Assert.IsNotNull(device);
      Assert.AreEqual(unit, device.UnitID);
      Assert.AreEqual(code, device.DeviceCode);
      Assert.AreEqual("client-" + code, device.ClientToken);
      Assert.AreEqual("server-" + code, device.ServerToken);
      Assert.AreEqual(new DateTime(2036, 1, 31, 10, 20, 30), device.Expires);
    }

    private static void SaveLegacy(object store, string filename) {
      using FileStream stream = new(filename, FileMode.Create);
#pragma warning disable SYSLIB0011 // Type or member is obsolete
      System.Runtime.Serialization.Formatters.Binary.BinaryFormatter formatter = new();
      try {
        formatter.Serialize(stream, store);
      } catch (NotSupportedException) {
        Assert.Inconclusive("The BinaryFormatter is not supported on this runtime, so old format files can't be created.");
      }
#pragma warning restore SYSLIB0011 // Type or member is obsolete
    }

    [TestMethod]
    public void TestDeviceExpiresIsReadFromJson() {
      AssertDevice(MakeDevice(7, "ABC123"), 7, "ABC123");
    }

    [TestMethod]
    public void TestDomainKeyStoreRoundTrip() {
      LocalDomainKeyStore store = new("https://one.example");
      store.Set(MakeDevice(1, "AAAAAA"));
      store.Set(MakeDevice(2, "BBBBBB"));
      store.Set(MakeDevice(1, "CCCCCC"), "https://two.example");
      store.Save(m_file);

      LocalDomainKeyStore loaded = LocalDomainKeyStore.Load(m_file);
      AssertDevice(loaded.Get(1, "https://one.example"), 1, "AAAAAA");
      AssertDevice(loaded.Get(2, "https://one.example"), 2, "BBBBBB");
      AssertDevice(loaded.Get(1, "https://two.example"), 1, "CCCCCC");
      Assert.IsNull(loaded.Get(2, "https://two.example"));
      Assert.IsNull(loaded.Get(1, "https://three.example"));
    }

    [TestMethod]
    public void TestDomainKeyStoreIsSavedAsJson() {
      LocalDomainKeyStore store = new("https://one.example");
      store.Set(MakeDevice(1, "AAAAAA"));
      store.Save(m_file);

      using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(m_file));
      JsonElement device = doc.RootElement.GetProperty("devices").GetProperty("https://one.example")[0];
      Assert.AreEqual("AAAAAA", device.GetProperty("activationCode").GetString());
      Assert.IsFalse(File.Exists(m_file + ".tmp"));
    }

    [TestMethod]
    public void TestDomainKeyStoreOverwritesExistingFile() {
      LocalDomainKeyStore store = new();
      store.Set(MakeDevice(1, "AAAAAA"));
      store.Save(m_file);
      store.Remove(store.Get(1)!);
      store.Set(MakeDevice(2, "BBBBBB"));
      store.Save(m_file);

      LocalDomainKeyStore loaded = LocalDomainKeyStore.Load(m_file);
      Assert.IsNull(loaded.Get(1));
      AssertDevice(loaded.Get(2), 2, "BBBBBB");
    }

    [TestMethod]
    public void TestLocalKeyStoreRoundTrip() {
      LocalKeyStore store = new();
      store.Set(MakeDevice(1, "AAAAAA"));
      store.Set(MakeDevice(2, "BBBBBB"));
      store.Save(m_file);

      LocalKeyStore loaded = LocalKeyStore.Load(m_file);
      AssertDevice(loaded.Get(1), 1, "AAAAAA");
      AssertDevice(loaded.Get(2), 2, "BBBBBB");
      Assert.IsNull(loaded.Get(3));
    }

    [TestMethod]
    public void TestMissingFileGivesEmptyKeyStore() {
      Assert.IsNull(LocalDomainKeyStore.Load(m_file).Get(1));
      Assert.IsNull(LocalKeyStore.Load(m_file).Get(1));
    }

    [TestMethod]
    public void TestInvalidFileThrows() {
      File.WriteAllText(m_file, "{ this is not json");
      Assert.ThrowsException<InvalidDataException>(() => LocalDomainKeyStore.Load(m_file));
      Assert.ThrowsException<InvalidDataException>(() => LocalKeyStore.Load(m_file));
      File.WriteAllBytes(m_file, [0, 1, 2, 3, 4, 5]);
      Assert.ThrowsException<InvalidDataException>(() => LocalDomainKeyStore.Load(m_file));
      Assert.ThrowsException<InvalidDataException>(() => LocalKeyStore.Load(m_file));
    }

    [TestMethod]
    public void TestDomainKeyStoreLoadsOldFormatAndConvertsToJson() {
      LocalDomainKeyStore store = new("https://one.example");
      store.Set(MakeDevice(1, "AAAAAA"));
      store.Set(MakeDevice(1, "CCCCCC"), "https://two.example");
      SaveLegacy(store, m_file);

      LocalDomainKeyStore loaded = LocalDomainKeyStore.Load(m_file);
      AssertDevice(loaded.Get(1, "https://one.example"), 1, "AAAAAA");
      AssertDevice(loaded.Get(1, "https://two.example"), 1, "CCCCCC");

      loaded.Save(m_file);
      Assert.AreEqual('{', File.ReadAllText(m_file).TrimStart()[0]);
      AssertDevice(LocalDomainKeyStore.Load(m_file).Get(1, "https://two.example"), 1, "CCCCCC");
    }

    [TestMethod]
    public void TestLocalKeyStoreLoadsOldFormatAndConvertsToJson() {
      LocalKeyStore store = new();
      store.Set(MakeDevice(1, "AAAAAA"));
      SaveLegacy(store, m_file);

      LocalKeyStore loaded = LocalKeyStore.Load(m_file);
      AssertDevice(loaded.Get(1), 1, "AAAAAA");

      loaded.Save(m_file);
      Assert.AreEqual('{', File.ReadAllText(m_file).TrimStart()[0]);
      AssertDevice(LocalKeyStore.Load(m_file).Get(1), 1, "AAAAAA");
    }
  }
}
