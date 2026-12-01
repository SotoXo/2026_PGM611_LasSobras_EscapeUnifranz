using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace EscapeUNIFRANZ.Core
{
    public enum MapSymbol
    {
        Player, Key, FullCan, EmptyCan, Elevator, Stairs, Door, Lock, Exit,
        Objective, Terminal, Item, Document, Floor, Map, Close
    }

    [Serializable]
    public sealed class ExploredMapMarker
    {
        public string id;
        public Vector2 position;
        public MapSymbol symbol;
        public bool blocked;
        public string objectiveId;
        public string targetZoneId;
        public bool temporary;
    }

    [Serializable]
    public sealed class ExploredMapSector
    {
        public string zoneId;
        public string label;
        public Vector2 origin, size;
        public int width, height;
        public List<ExploredMapMarker> markers = new List<ExploredMapMarker>();
        [SerializeField] private string cells;
        [NonSerialized] private byte[] pixels;

        public Rect Bounds => new Rect(origin, size);
        public int Revision { get; private set; }
        public int GeometryRevision { get; private set; }
        public bool Dirty { get; private set; }

        public byte[] Pixels
        {
            get
            {
                if (pixels != null) return pixels;
                pixels = new byte[width * height];
                if (string.IsNullOrEmpty(cells)) return pixels;
                try
                {
                    using var stream = new MemoryStream(Convert.FromBase64String(cells));
                    using var data = new DeflateStream(stream, CompressionMode.Decompress);
                    int offset = 0;
                    while (offset < pixels.Length)
                    {
                        int count = data.Read(pixels, offset, pixels.Length - offset);
                        if (count == 0) break;
                        offset += count;
                    }
                    if (offset != pixels.Length) Array.Clear(pixels, 0, pixels.Length);
                }
                catch (Exception error) when (error is FormatException || error is InvalidDataException || error is IOException)
                {
                    Array.Clear(pixels, 0, pixels.Length);
                }
                return pixels;
            }
        }

        public void Reveal(int index, byte value)
        {
            if (value == 0 || Pixels[index] == value) return;
            Pixels[index] = value;
            GeometryRevision++;
            Changed();
        }

        public ExploredMapMarker FindMarker(string id)
        {
            foreach (var marker in markers)
                if (marker.id == id) return marker;
            return null;
        }

        public void Record(string id, Vector2 position, MapSymbol symbol, bool blocked,
            string objectiveId = null, string targetZoneId = null, bool temporary = false)
        {
            var marker = FindMarker(id);
            if (marker != null && marker.position == position && marker.symbol == symbol &&
                marker.blocked == blocked && marker.objectiveId == objectiveId && marker.targetZoneId == targetZoneId)
                return;
            if (marker == null)
            {
                marker = new ExploredMapMarker { id = id };
                markers.Add(marker);
            }
            marker.position = position;
            marker.symbol = symbol;
            marker.blocked = blocked;
            marker.objectiveId = objectiveId;
            marker.targetZoneId = targetZoneId;
            marker.temporary = temporary;
            Changed();
        }

        public void Forget(string id)
        {
            int index = markers.FindIndex(marker => marker.id == id);
            if (index < 0) return;
            markers.RemoveAt(index);
            Changed();
        }

        private void Changed()
        {
            Dirty = true;
            Revision++;
        }

        internal bool Pack()
        {
            if (!Dirty) return false;
            using var stream = new MemoryStream();
            using (var data = new DeflateStream(stream, System.IO.Compression.CompressionLevel.Fastest, true))
                data.Write(Pixels, 0, Pixels.Length);
            cells = Convert.ToBase64String(stream.ToArray());
            Dirty = false;
            return true;
        }
    }

    public sealed partial class GameState
    {
        [SerializeField] private List<ExploredMapSector> exploredMapSectors = new List<ExploredMapSector>();
        public IReadOnlyList<ExploredMapSector> ExploredMapSectors =>
            exploredMapSectors ??= new List<ExploredMapSector>();

        public ExploredMapSector GetOrCreateMapSector(string zone, string label, Rect bounds, int width, int height)
        {
            exploredMapSectors ??= new List<ExploredMapSector>();
            var sector = exploredMapSectors.Find(entry => entry.zoneId == zone);
            if (sector != null && sector.Bounds == bounds && sector.width == width && sector.height == height)
                return sector;
            if (sector != null) exploredMapSectors.Remove(sector);
            sector = new ExploredMapSector
            {
                zoneId = zone, label = label, origin = bounds.position, size = bounds.size,
                width = width, height = height
            };
            exploredMapSectors.Add(sector);
            return sector;
        }

        internal bool HasValidMapExploration()
        {
            foreach (var sector in ExploredMapSectors)
                if (sector == null || string.IsNullOrEmpty(sector.zoneId) ||
                    sector.width < 1 || sector.width > 384 || sector.height < 1 || sector.height > 384 ||
                    !(sector.size.x > 0) || !(sector.size.y > 0) ||
                    sector.markers == null || sector.markers.Contains(null))
                    return false;
            return true;
        }

        internal void DropTemporaryMapMarkers()
        {
            foreach (var sector in ExploredMapSectors)
                sector.markers.RemoveAll(marker => marker.temporary);
        }

        internal bool PackMapExploration()
        {
            bool changed = false;
            foreach (var sector in ExploredMapSectors)
                changed |= sector.Pack();
            return changed;
        }
    }
}
