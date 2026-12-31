// The browser part of KlyPlot: node --test tests/js/*.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { groupAt, panelAt, pointAt, sentence, step, fit, grip, shift, around } from '../../src/Klyroo.Charts/wwwroot/Klyroo.Charts.lib.module.js';

const columns = {
  f: 'x',
  g: [
    { t: 'Jan', x: 100, y: 20, r: [['A', '10', 'chart-1'], ['B', '30', 'chart-2']], p: [{ i: 0, x: 90, y: 80, h: [80, 80, 20, 40] }, { i: 1, x: 110, y: 20, h: [100, 20, 20, 100] }] },
    { t: 'Feb', x: 200, y: 50, r: [['', '5']], p: [{ i: 2, x: 200, y: 50, c: 'chart-1' }] },
  ],
};

test('a column is found by its x alone', () => {
  assert.equal(groupAt(columns, 149, 500), 0);
  assert.equal(groupAt(columns, 151, 0), 1);
});

test('the bar under the pointer wins over a nearer center', () => {
  assert.equal(pointAt(columns.g[0], 101, 118), 1);
  assert.equal(pointAt(columns.g[0], 81, 119), 0);
  assert.equal(pointAt(columns.g[0], 60, 80), 0);
});

test('an item is found within reach, a shape only from inside', () => {
  const dots = { f: 'n', g: [{ x: 10, y: 10, p: [{ i: 0, x: 10, y: 10 }] }, { x: 100, y: 10, p: [{ i: 1, x: 100, y: 10 }] }] };
  assert.equal(groupAt(dots, 30, 10), 0);
  assert.equal(groupAt(dots, 55, 10), -1);
  const cells = { f: 'n', g: [{ x: 10, y: 10, p: [{ i: 0, x: 10, y: 10, h: [0, 0, 20, 20] }] }] };
  assert.equal(groupAt(cells, 19, 19), 0);
  assert.equal(groupAt(cells, 21, 10), -1);
});

test('a slice is found by its angle, clockwise from the top', () => {
  const pie = {
    f: 'n',
    g: [
      { x: 0, y: 0, p: [{ i: 0, x: 0, y: 0, h: [50, 50, 0, Math.PI, 10, 50] }] },
      { x: 0, y: 0, p: [{ i: 1, x: 0, y: 0, h: [50, 50, Math.PI, 2 * Math.PI, 10, 50] }] },
    ],
  };
  assert.equal(groupAt(pie, 80, 50), 0);
  assert.equal(groupAt(pie, 20, 50), 1);
  assert.equal(groupAt(pie, 52, 50), -1);
});

// Four panels, two by two, the last place empty, and the third panel with one value.
const panels = {
  f: 'x',
  q: [[0, 0, 100, 50], [120, 0, 220, 50], [0, 80, 100, 130]],
  g: [
    { q: 0, x: 25, y: 10, p: [{ i: 0, x: 25, y: 10 }] },
    { q: 0, x: 75, y: 10, p: [{ i: 1, x: 75, y: 10 }] },
    { q: 1, x: 145, y: 10, p: [{ i: 2, x: 145, y: 10 }] },
    { q: 1, x: 195, y: 10, p: [{ i: 3, x: 195, y: 10 }] },
    { q: 2, x: 75, y: 90, p: [{ i: 4, x: 75, y: 90 }] },
  ],
};

test('a position answers in its own panel, or in the closest one', () => {
  assert.equal(panelAt(panels, 125, 10), 1);
  assert.equal(panelAt(columns, 125, 10), -1);
  assert.equal(groupAt(panels, 99, 40), 1);
  assert.equal(groupAt(panels, 119, 40), 2);
  assert.equal(groupAt(panels, 10, 129), 4);
});

test('the arrow keys go through the values, and across the panels', () => {
  assert.equal(step(panels, -1, 'ArrowRight'), 0);
  assert.equal(step(panels, 1, 'ArrowRight'), 2);
  assert.equal(step(panels, 2, 'ArrowLeft'), 1);
  assert.equal(step(panels, 1, 'ArrowDown'), 4);
  assert.equal(step(panels, 4, 'ArrowUp'), 1);
  assert.equal(step(panels, 3, 'ArrowDown'), 4);
  assert.equal(step(panels, 0, 'ArrowUp'), 0);
  assert.equal(step(panels, 0, 'End'), 4);
  assert.equal(step(panels, 0, 'x'), undefined);
  // In a single line, the panels follow one another.
  const line = { ...panels, q: panels.q.slice(0, 2), g: panels.g.slice(0, 4) };
  assert.equal(step(line, 1, 'ArrowDown'), 3);
  assert.equal(step(line, 3, 'ArrowUp'), 1);
  assert.equal(step(line, 3, 'ArrowDown'), 3);
  // Read from top to bottom, the other two keys do it.
  const rows = { f: 'y', q: [[0, 0, 100, 50], [120, 0, 220, 50]], g: [{ q: 0, x: 9, y: 10, p: [{}] }, { q: 0, x: 9, y: 40, p: [{}] }, { q: 1, x: 130, y: 40, p: [{}] }] };
  assert.equal(step(rows, 0, 'ArrowDown'), 1);
  assert.equal(step(rows, 1, 'ArrowRight'), 2);
});

test('without panels every arrow key goes to the next value or to the one before', () => {
  assert.equal(step(columns, 0, 'ArrowDown'), 1);
  assert.equal(step(columns, 1, 'ArrowRight'), 1);
  assert.equal(step(columns, 1, 'ArrowUp'), 0);
  assert.equal(step(columns, -1, 'ArrowLeft'), 1);
});

test('a group reads as one sentence', () => {
  assert.equal(sentence(columns.g[0]), 'Jan: A 10, B 30');
  assert.equal(sentence(columns.g[1]), 'Feb: 5');
  assert.equal(sentence({ t: '', r: [['x', '1']] }), 'x 1');
});

test('a drawing narrower or wider than its box is centered', () => {
  assert.deepEqual(fit({ left: 0, top: 0, width: 1000, height: 320 }, 640, 320), { scale: 1, left: 180, top: 0 });
  assert.deepEqual(fit({ left: 10, top: 5, width: 320, height: 320 }, 640, 320), { scale: 0.5, left: 10, top: 85 });
});

const near = (one, other) => one.forEach((value, i) => assert.ok(Math.abs(value - other[i]) < 1e-9, `${one} / ${other}`));

test('a zoom keeps what is under the pointer, and a move what is under the finger', () => {
  near(grip([0, 1, 0.01], 2, 0.5), [0.25, 0.75, 0.01]);
  near(grip([0, 1, 0.01], 4, 0), [0, 0.25, 0.01]);
  near(grip([0.2, 0.4, 0.01], 1, 0.75, 0.25), [0.3, 0.5, 0.01]);
  // Two fingers do both: what was at a quarter is now in the middle, twice as large.
  near(grip([0.2, 0.6, 0.01], 2, 0.25, 0.5), [0.2, 0.4, 0.01]);
});

test('a window stays on its axis, and no smaller than the chart can show', () => {
  near(grip([0.7, 0.9, 0.1], 1, 1, 0), [0.8, 1, 0.1]);
  assert.deepEqual(grip([0.5, 0.6, 0.1], 8, 0.5), [0.5, 0.6, 0.1]);
  assert.deepEqual(grip([0.4, 0.6, 0.1], 1e-9, 0.5), [0, 1, 0.1]);
});

test('the preview puts the drawing where .NET will', () => {
  const [scale, move] = shift([0, 1], [0.25, 0.75], 100, 300);
  assert.equal(scale, 2);
  // A quarter of the axis was at 150, and is the left side of the next drawing.
  assert.equal(scale * 150 + move, 100);
  assert.equal(scale * 250 + move, 300);
  assert.deepEqual(shift([0.2, 0.4], [0.2, 0.4], 100, 300), [1, 0]);
});

test('a selection with the keyboard goes around every value of its groups', () => {
  assert.deepEqual(around(columns.g), [89, 19, 201, 81]);
  assert.deepEqual(around([columns.g[1]]), [199, 49, 201, 51]);
});

test('both Blazor startup hooks share one set of plot event registrations', async () => {
  const { afterStarted, afterWebStarted } = await import('../../src/Klyroo.Charts/wwwroot/Klyroo.Charts.lib.module.js');
  const handlers = new Map();
  const blazor = { registerCustomEventType(name, handler) {
    assert.equal(handlers.has(name), false);
    handlers.set(name, handler);
  } };
  afterStarted(blazor);
  afterWebStarted(blazor);
  assert.equal(handlers.get('klypick').browserEventName, 'kly-pick');
  assert.deepEqual(handlers.get('klypick').createEventArgs({ detail: { row: 3, series: 2 } }), { row: 3, series: 2 });
  assert.equal(handlers.get('klyresize').browserEventName, 'kly-resize');
  assert.deepEqual(handlers.get('klyresize').createEventArgs({ detail: { width: 720 } }), { width: 720 });
  const view = { left: 0.2, right: 0.6, top: null, bottom: null, request: 4, done: true };
  assert.equal(handlers.get('klyview').browserEventName, 'kly-view');
  assert.deepEqual(handlers.get('klyview').createEventArgs({ detail: view }), view);
  const brush = { x1: 1, y1: 2, x2: 3, y2: 4, clear: false, request: 5 };
  assert.equal(handlers.get('klybrush').browserEventName, 'kly-brush');
  assert.deepEqual(handlers.get('klybrush').createEventArgs({ detail: brush }), brush);
});
