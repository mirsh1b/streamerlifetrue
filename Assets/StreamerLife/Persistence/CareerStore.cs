using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;

namespace StreamerLifeTrue
{
    public enum CareerLoadStatus { Missing, Loaded, Recovered, Invalid }

    public sealed class CareerLoadResult
    {
        internal CareerLoadResult(CareerLoadStatus status, CareerProfile profile, string message)
        { Status = status; Profile = profile; Message = message; }
        public CareerLoadStatus Status { get; }
        public CareerProfile Profile { get; }
        public string Message { get; }
    }

    [DataContract]
    internal sealed class SaveEnvelope
    {
        [DataMember(IsRequired = true)] public int FormatVersion { get; set; }
        [DataMember(IsRequired = true)] public string Data { get; set; }
        [DataMember(IsRequired = true)] public string Checksum { get; set; }
    }

    // One slot; locked, revision-checked, validated and atomically replaced.
    // Unity caller passes Application.persistentDataPath. Does not touch any existing directory on construction.
    public sealed class CareerStore
    {
        private const int MaxFileBytes = 2 * 1024 * 1024;
        private readonly string _directory;
        public CareerStore(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException("Save directory is required.", nameof(directory));
            _directory = Path.GetFullPath(directory);
        }
        public string SavePath => Path.Combine(_directory, "career.json");
        public string BackupPath => Path.Combine(_directory, "career.json.bak");
        private string LockPath => Path.Combine(_directory, "career.lock");

        public CareerLoadResult Load()
        {
            try
            {
                if (TryRead(SavePath, out CareerProfile primary))
                    return new CareerLoadResult(CareerLoadStatus.Loaded, primary, null);
                if (TryRead(BackupPath, out CareerProfile backup))
                    return new CareerLoadResult(CareerLoadStatus.Recovered, backup,
                        "Основное сохранение повреждено. Загружена резервная копия; последний шаг мог не сохраниться.");
                if (!ExistsChecked(SavePath) && !ExistsChecked(BackupPath))
                    return new CareerLoadResult(CareerLoadStatus.Missing, null, null);
            }
            catch (Exception e) when (IsReadFailure(e))
            {
                return new CareerLoadResult(CareerLoadStatus.Invalid, null, "Не удалось прочитать сохранение.");
            }
            return new CareerLoadResult(CareerLoadStatus.Invalid, null,
                "Сохранение и резервная копия повреждены. Не затираем их без вашего подтверждения.");
        }

        internal bool Commit(CareerProfile candidate, CareerProfile expected, CareerLoadStatus expectedStatus,
            bool reset, out string error)
        {
            error = null;
            string temporary = null;
            try
            {
                if (candidate == null || !candidate.IsValid()) { error = "Некорректное состояние карьеры."; return false; }
                Directory.CreateDirectory(_directory);
                using (var guard = new FileStream(LockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
                {
                    CareerLoadResult actual = Load();
                    bool matches = actual.Status == expectedStatus ||
                        actual.Status == CareerLoadStatus.Recovered && expectedStatus == CareerLoadStatus.Loaded;
                    if (actual.Profile != null && expected != null)
                        matches = matches && actual.Profile.CareerId == expected.CareerId && actual.Profile.Revision == expected.Revision;
                    else matches = matches && actual.Profile == null;

                    if (!matches)
                    {
                        error = "Сохранение изменилось после загрузки. Перезапустите игру, чтобы не потерять прогресс.";
                        return false;
                    }
                    if (!reset && (actual.Profile == null || candidate.CareerId != expected.CareerId ||
                        candidate.Revision != expected.Revision + 1))
                    {
                        error = "Не удалось подтвердить последовательность сохранения.";
                        return false;
                    }
                    if (reset && actual.Profile != null && candidate.CareerId == actual.Profile.CareerId)
                    {
                        error = "Новая карьера должна иметь новый идентификатор.";
                        return false;
                    }

                    temporary = Path.Combine(_directory, "career." + Guid.NewGuid().ToString("N") + ".tmp");
                    byte[] data = Encode(candidate);
                    if (data.Length > MaxFileBytes)
                    {
                        error = "Сохранение превысило допустимый размер."; return false;
                    }
                    using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        output.Write(data, 0, data.Length);
                        output.Flush(true);
                    }
                    if (!TryRead(temporary, out CareerProfile verified) ||
                        verified.CareerId != candidate.CareerId || verified.Revision != candidate.Revision)
                    {
                        error = "Не удалось проверить временное сохранение."; return false;
                    }
                    if (File.Exists(SavePath))
                    {
                        if (actual.Status == CareerLoadStatus.Loaded)
                            File.Replace(temporary, SavePath, BackupPath);
                        else
                            // Keep a valid backup when replacing corrupt primary; never back up corruption over it.
                            File.Replace(temporary, SavePath, null);
                    }
                    else File.Move(temporary, SavePath);
                    temporary = null;
                    return true;
                }
            }
            catch (Exception e) when (IsReadFailure(e))
            {
                error = "Не удалось записать сохранение. Проверьте свободное место и доступ к файлам.";
                return false;
            }
            finally
            {
                if (temporary != null)
                {
                    try { File.Delete(temporary); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        private static byte[] Encode(CareerProfile profile)
        {
            string body = Encoding.UTF8.GetString(Serialize(profile));
            var envelope = new SaveEnvelope { FormatVersion = 1, Data = body, Checksum = Checksum(body) };
            return Serialize(envelope);
        }

        private static bool TryRead(string path, out CareerProfile profile)
        {
            profile = null;
            try
            {
                using (var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                {
                    if (input.Length <= 0 || input.Length > MaxFileBytes) return false;
                    var envelope = (SaveEnvelope)Serializer(typeof(SaveEnvelope)).ReadObject(input);
                    if (envelope == null || envelope.FormatVersion != 1 || string.IsNullOrEmpty(envelope.Data) ||
                        envelope.Checksum != Checksum(envelope.Data)) return false;
                    using (var body = new MemoryStream(Encoding.UTF8.GetBytes(envelope.Data), false))
                    {
                        var loaded = (CareerProfile)Serializer(typeof(CareerProfile)).ReadObject(body);
                        if (loaded == null || !loaded.IsValid()) return false;
                        profile = loaded;
                        return true;
                    }
                }
            }
            catch (Exception e) when (IsReadFailure(e))
            { return false; }
        }

        private static DataContractJsonSerializer Serializer(Type type)
        {
            return new DataContractJsonSerializer(type,
                new DataContractJsonSerializerSettings { MaxItemsInObjectGraph = 120000 });
        }

        private static byte[] Serialize(object value)
        {
            using (var result = new MemoryStream())
            {
                Serializer(value.GetType()).WriteObject(result, value);
                return result.ToArray();
            }
        }

        private static string Checksum(string value)
        {
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }

        private static bool ExistsChecked(string path)
        {
            try { File.GetAttributes(path); return true; }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
        }

        private static bool IsReadFailure(Exception e)
        {
            return e is IOException || e is UnauthorizedAccessException || e is SerializationException ||
                e is InvalidDataException || e is ArgumentException || e is NotSupportedException ||
                e is System.Xml.XmlException || e is OverflowException;
        }
    }
}
