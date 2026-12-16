using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AnimalScanner.Actions;
using AnimalScanner.AI;
using AnimalScanner.Media;
using Newtonsoft.Json;
using UnityEngine;

namespace AnimalScanner.Collection
{
    /// <summary>圖鑑中的一筆資料(每個物種一筆)。</summary>
    [Serializable]
    public class CollectionEntry
    {
        public string animalId;
        public string commonName;
        public string scientificName;
        public string category;
        public string summary;
        public string diet;
        public string habitat;
        public string behavior;
        public string funFact;
        public float confidence;
        public string thumbnailFile;   // 相對於 persistentDataPath/collection/thumbs
        public string firstSeenUtc;
        public string lastSeenUtc;
        public int seenCount;

        public AnimalInfo ToAnimalInfo() => new AnimalInfo
        {
            id = animalId, commonName = commonName, scientificName = scientificName, category = category,
            summary = summary, diet = diet, habitat = habitat, behavior = behavior, funFact = funFact, confidence = confidence
        };
    }

    [Serializable]
    class CollectionFile
    {
        public int version = 1;
        public List<CollectionEntry> entries = new List<CollectionEntry>();
    }

    /// <summary>
    /// 個人圖鑑：本機 JSON 儲存 + PNG 縮圖。
    /// 位置：Application.persistentDataPath/collection/collection.json 與 thumbs/*.png
    /// </summary>
    public class CollectionStore
    {
        public const int ThumbnailSize = 256;

        readonly string _dir;
        readonly string _thumbDir;
        readonly string _file;
        CollectionFile _data = new CollectionFile();
        readonly Dictionary<string, Texture2D> _thumbCache = new Dictionary<string, Texture2D>();

        public event Action Changed;

        public IReadOnlyList<CollectionEntry> Entries => _data.entries;
        public int Count => _data.entries.Count;
        public string FolderPath => _dir;

        public CollectionStore(string rootDir = null)
        {
            _dir = Path.Combine(rootDir ?? Application.persistentDataPath, "collection");
            _thumbDir = Path.Combine(_dir, "thumbs");
            _file = Path.Combine(_dir, "collection.json");
            Directory.CreateDirectory(_thumbDir);
            Load();
        }

        public void Load()
        {
            try
            {
                if (File.Exists(_file))
                    _data = JsonConvert.DeserializeObject<CollectionFile>(File.ReadAllText(_file)) ?? new CollectionFile();
            }
            catch (Exception e)
            {
                Debug.LogError("[Collection] 讀取失敗，備份後重新開始：" + e.Message);
                try { File.Copy(_file, _file + ".broken", true); } catch { /* ignore */ }
                _data = new CollectionFile();
            }
            if (_data.entries == null) _data.entries = new List<CollectionEntry>();
        }

        void Save()
        {
            var tmp = _file + ".tmp";
            File.WriteAllText(tmp, JsonConvert.SerializeObject(_data, Formatting.Indented));
            if (File.Exists(_file)) File.Delete(_file);
            File.Move(tmp, _file);
            Changed?.Invoke();
        }

        public CollectionEntry Get(string animalId) => _data.entries.FirstOrDefault(e => e.animalId == animalId);
        public bool Contains(string animalId) => Get(animalId) != null;

        /// <summary>新增或更新一筆。回傳 true 代表是新發現的物種。</summary>
        public bool AddOrUpdate(AnimalInfo a, Texture2D photo)
        {
            if (a == null || !ActionValidator.IsValidAnimalId(a.id)) return false;
            var now = DateTime.UtcNow.ToString("o");
            var e = Get(a.id);
            bool isNew = e == null;
            if (isNew)
            {
                e = new CollectionEntry { animalId = a.id, firstSeenUtc = now };
                _data.entries.Insert(0, e);
            }
            e.commonName = a.commonName;
            e.scientificName = a.scientificName;
            e.category = a.category;
            if (!string.IsNullOrEmpty(a.summary)) e.summary = a.summary;
            if (isNew || string.IsNullOrEmpty(e.diet)) e.diet = a.diet;
            if (isNew || string.IsNullOrEmpty(e.habitat)) e.habitat = a.habitat;
            if (isNew || string.IsNullOrEmpty(e.behavior)) e.behavior = a.behavior;
            if (isNew || string.IsNullOrEmpty(e.funFact)) e.funFact = a.funFact;
            e.confidence = Mathf.Max(e.confidence, a.confidence);
            e.lastSeenUtc = now;
            e.seenCount++;

            if (photo != null)
            {
                try
                {
                    var thumb = ImageUtils.MakeSquareThumbnail(photo, ThumbnailSize);
                    var fileName = a.id + ".png";
                    File.WriteAllBytes(Path.Combine(_thumbDir, fileName), thumb.EncodeToPNG());
                    e.thumbnailFile = fileName;
                    if (_thumbCache.TryGetValue(a.id, out var old) && old != null) UnityEngine.Object.Destroy(old);
                    _thumbCache[a.id] = thumb;
                }
                catch (Exception ex) { Debug.LogWarning("[Collection] 縮圖儲存失敗：" + ex.Message); }
            }
            Save();
            return isNew;
        }

        public bool UpdateField(string animalId, string field, string value)
        {
            var e = Get(animalId);
            if (e == null) return false; // 還沒收錄的動物不更新(例如信心太低沒存入)
            switch (field)
            {
                case "diet": e.diet = value; break;
                case "habitat": e.habitat = value; break;
                case "behavior": e.behavior = value; break;
                case "funFact": e.funFact = value; break;
                default: return false;
            }
            Save();
            return true;
        }

        public void Remove(string animalId)
        {
            var e = Get(animalId);
            if (e == null) return;
            _data.entries.Remove(e);
            if (!string.IsNullOrEmpty(e.thumbnailFile))
            {
                try { File.Delete(Path.Combine(_thumbDir, e.thumbnailFile)); } catch { /* ignore */ }
            }
            if (_thumbCache.TryGetValue(animalId, out var t) && t != null) UnityEngine.Object.Destroy(t);
            _thumbCache.Remove(animalId);
            Save();
        }

        public Texture2D GetThumbnail(CollectionEntry e)
        {
            if (e == null || string.IsNullOrEmpty(e.thumbnailFile)) return null;
            if (_thumbCache.TryGetValue(e.animalId, out var cached) && cached != null) return cached;
            var path = Path.Combine(_thumbDir, e.thumbnailFile);
            if (!File.Exists(path)) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(path))) { UnityEngine.Object.Destroy(tex); return null; }
            _thumbCache[e.animalId] = tex;
            return tex;
        }
    }
}
