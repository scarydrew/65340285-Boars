using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Incremental.Core
{
    /// <summary>
    /// Ultra-compact sparse bitset registry tracking defeated boars across all 65,340,285 boars
    /// (335,241 chunks x up to 195 boars/chunk):
    /// - Untouched chunks use 0 bytes in RAM and 0 bytes on disk.
    /// - Partially cleared chunks use only 25 bytes (200 bits).
    /// - Fully cleared chunks collapse to a single 4-byte chunk index!
    /// </summary>
    public sealed class BoarClearRegistry
    {
        public const int MaxBoarsPerChunk = 200;
        public const int BytesPerChunk = 25; // 25 * 8 = 200 bits
        private const uint MagicHeader = 0x31524142; // "BAR1"

        private readonly HashSet<int> _fullyClearedChunks = new HashSet<int>();
        private readonly Dictionary<int, byte[]> _partialChunks = new Dictionary<int, byte[]>();
        private readonly Dictionary<int, ushort> _partialCounts = new Dictionary<int, ushort>();

        public long TotalDefeatedCount { get; private set; }
        public int TouchedChunkCount => _fullyClearedChunks.Count + _partialChunks.Count;

        public void Clear()
        {
            _fullyClearedChunks.Clear();
            _partialChunks.Clear();
            _partialCounts.Clear();
            TotalDefeatedCount = 0;
        }

        public bool IsChunkFullyCleared(int chunkIdx) => _fullyClearedChunks.Contains(chunkIdx);

        public bool IsDefeated(int chunkIdx, int localSlot)
        {
            if (chunkIdx < 0 || localSlot < 0 || localSlot >= MaxBoarsPerChunk)
                return false;

            if (_fullyClearedChunks.Contains(chunkIdx))
                return true;

            if (!_partialChunks.TryGetValue(chunkIdx, out byte[] bits))
                return false;

            int byteIdx = localSlot >> 3;
            int bitMask = 1 << (localSlot & 7);
            return (bits[byteIdx] & bitMask) != 0;
        }

        public bool MarkDefeated(int chunkIdx, int localSlot, int chunkBoarTotal)
        {
            if (chunkIdx < 0 || localSlot < 0 || localSlot >= MaxBoarsPerChunk)
                return false;

            if (_fullyClearedChunks.Contains(chunkIdx))
                return false;

            if (!_partialChunks.TryGetValue(chunkIdx, out byte[] bits))
            {
                bits = new byte[BytesPerChunk];
                _partialChunks[chunkIdx] = bits;
                _partialCounts[chunkIdx] = 0;
            }

            int byteIdx = localSlot >> 3;
            int bitMask = 1 << (localSlot & 7);
            if ((bits[byteIdx] & bitMask) != 0)
                return false;

            bits[byteIdx] |= (byte)bitMask;
            ushort newCount = (ushort)(_partialCounts[chunkIdx] + 1);
            _partialCounts[chunkIdx] = newCount;
            TotalDefeatedCount++;

            if (chunkBoarTotal > 0 && newCount >= chunkBoarTotal)
            {
                _partialChunks.Remove(chunkIdx);
                _partialCounts.Remove(chunkIdx);
                _fullyClearedChunks.Add(chunkIdx);
            }

            return true;
        }

        public void SaveToFile(string path)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                using var bw = new BinaryWriter(fs);

                bw.Write(MagicHeader);
                bw.Write(TotalDefeatedCount);

                bw.Write(_fullyClearedChunks.Count);
                foreach (int c in _fullyClearedChunks)
                    bw.Write(c);

                bw.Write(_partialChunks.Count);
                foreach (var kv in _partialChunks)
                {
                    bw.Write(kv.Key);
                    bw.Write(_partialCounts[kv.Key]);
                    bw.Write(kv.Value, 0, BytesPerChunk);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BoarClearRegistry] Save failed: {ex.Message}");
            }
        }

        public void LoadFromFile(string path)
        {
            Clear();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return;

            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                using var br = new BinaryReader(fs);

                uint magic = br.ReadUInt32();
                if (magic != MagicHeader)
                    return;

                TotalDefeatedCount = br.ReadInt64();

                int fullCount = br.ReadInt32();
                for (int i = 0; i < fullCount; i++)
                    _fullyClearedChunks.Add(br.ReadInt32());

                int partialCount = br.ReadInt32();
                for (int i = 0; i < partialCount; i++)
                {
                    int chunkIdx = br.ReadInt32();
                    ushort cnt = br.ReadUInt16();
                    byte[] bits = br.ReadBytes(BytesPerChunk);
                    if (bits.Length == BytesPerChunk)
                    {
                        _partialChunks[chunkIdx] = bits;
                        _partialCounts[chunkIdx] = cnt;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BoarClearRegistry] Load failed, starting fresh: {ex.Message}");
                Clear();
            }
        }
    }
}
