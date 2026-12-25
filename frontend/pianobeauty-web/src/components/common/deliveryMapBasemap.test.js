import test from 'node:test';
import assert from 'node:assert/strict';
import { addRasterBasemap } from './deliveryMapBasemap.js';

function setup(t, options = {}) {
  const timers = [];
  const cleared = [];
  t.mock.method(globalThis, 'setTimeout', (callback, delay) => {
    const timer = { callback, delay };
    timers.push(timer);
    return timer;
  });
  t.mock.method(globalThis, 'clearTimeout', (timer) => cleared.push(timer));
  const availability = [];
  const map = {};
  const layer = {
    removed: 0,
    on(events) { this.events = events; return this; },
    off(events) { assert.equal(events, this.events); this.detached = true; return this; },
    addTo(target) {
      assert.equal(target, map);
      if (options.attachError) throw options.attachError;
      return this;
    },
    remove() { this.removed++; },
  };
  const L = {
    tileLayer(url, config) {
      layer.url = url;
      layer.options = config;
      return layer;
    },
  };
  return { L, map, layer, timers, cleared, availability,
    options: { onUnavailable: (value) => availability.push(value), ...options } };
}

test('delivery tiles use HTTPS, visible attribution and load after map movement settles', (t) => {
  const s = setup(t);
  const dispose = addRasterBasemap(s.L, s.map, s.options);
  assert.equal(s.layer.url, 'https://tile.openstreetmap.org/{z}/{x}/{y}.png');
  assert.match(s.layer.options.attribution, /https:\/\/www.openstreetmap.org\/copyright/);
  assert.equal(s.layer.options.updateWhenIdle, true);
  assert.equal(s.layer.options.updateWhenZooming, false);
  assert.equal(s.layer.options.keepBuffer, 1);
  assert.equal(s.layer.options.maxZoom, 19);
  dispose();
});

test('a configured raster provider retains its own URL and attribution', (t) => {
  const s = setup(t, { tileUrl: 'https://tiles.example.test/{z}/{x}/{y}.png', attribution: 'Test provider' });
  const dispose = addRasterBasemap(s.L, s.map, s.options);
  assert.equal(s.layer.url, s.options.tileUrl);
  assert.equal(s.layer.options.attribution, 'Test provider');
  dispose();
});

test('slow tiles report unavailable and recover after a successful tile without removing the map', (t) => {
  const s = setup(t);
  const dispose = addRasterBasemap(s.L, s.map, s.options);
  s.layer.events.loading();
  assert.equal(s.timers[0].delay, 8000);
  s.timers[0].callback();
  assert.equal(s.availability.at(-1), true);
  s.layer.events.tileload();
  assert.equal(s.availability.at(-1), false);
  assert.ok(s.cleared.includes(s.timers[0]));
  assert.equal(s.layer.removed, 0);
  dispose();
});

test('a completed batch with no successful tiles reports unavailable but keeps the picker usable', (t) => {
  const s = setup(t);
  const dispose = addRasterBasemap(s.L, s.map, s.options);
  s.layer.events.loading();
  s.layer.events.load();
  assert.equal(s.availability.at(-1), true);
  assert.equal(s.layer.removed, 0);
  assert.ok(s.cleared.includes(s.timers[0]));
  dispose();
});

test('closing the picker cancels pending work and ignores late tile callbacks', (t) => {
  const s = setup(t);
  const dispose = addRasterBasemap(s.L, s.map, s.options);
  const events = s.layer.events;
  events.loading();
  dispose();
  assert.equal(s.layer.detached, true);
  assert.equal(s.layer.removed, 1);
  assert.ok(s.cleared.includes(s.timers[0]));
  events.loading();
  events.tileload();
  events.load();
  s.timers[0].callback();
  assert.deepEqual(s.availability, []);
  assert.equal(s.timers.length, 1);
});

test('layer attachment failure cleans up and remains visible to the dialog error handler', (t) => {
  const error = new Error('Map layer failed');
  const s = setup(t, { attachError: error });
  assert.throws(() => addRasterBasemap(s.L, s.map, s.options), (cause) => cause === error);
  assert.equal(s.layer.detached, true);
  assert.equal(s.layer.removed, 1);
});
