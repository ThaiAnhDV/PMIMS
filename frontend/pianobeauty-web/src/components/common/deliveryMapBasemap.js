const OSM_TILE_URL = 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
const OSM_ATTRIBUTION =
  '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener noreferrer">OpenStreetMap</a> contributors';

// The delivery picker needs a 2D background; Leaflet also owns its pins and events.
export function addRasterBasemap(L, map, { tileUrl, attribution, onUnavailable }) {
  const layer = L.tileLayer(tileUrl || OSM_TILE_URL, {
    maxZoom: 19,
    attribution: attribution || OSM_ATTRIBUTION,
    updateWhenIdle: true,
    updateWhenZooming: false,
    keepBuffer: 1,
  });
  let active = true;
  let loaded = false;
  let timer;
  const events = {
    loading() {
      if (!active) return;
      loaded = false;
      clearTimeout(timer);
      timer = setTimeout(() => {
        if (active && !loaded) onUnavailable(true);
      }, 8000);
    },
    tileload() {
      if (!active) return;
      loaded = true;
      clearTimeout(timer);
      onUnavailable(false);
    },
    load() {
      clearTimeout(timer);
      if (active) onUnavailable(!loaded);
    },
  };
  const dispose = () => {
    active = false;
    clearTimeout(timer);
    layer.off(events);
    layer.remove();
  };
  layer.on(events);
  try {
    layer.addTo(map);
  } catch (error) {
    dispose();
    throw error;
  }
  return dispose;
}
