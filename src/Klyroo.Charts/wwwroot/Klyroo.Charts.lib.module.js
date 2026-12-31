// The browser part of KlyPlot: the tooltip, the arrow keys, the picks and the width. Blazor loads this module by its name. The drawing, the texts
// and the numbers come from .NET (data-plot, written by PlotPayload.cs): nothing here goes to the server but a pick, a width, and the part of the
// chart the reader zooms to or selects. While .NET draws that part, the drawing that is there moves in its place.

const SVG = 'http://www.w3.org/2000/svg';
const REACH = 40;
// How much larger one key makes the drawing, and how far a pointer moves before it drags.
const ZOOM = 1.5;
const DRAG = 4;

const inside = (hit, x, y) => {
  if (hit.length === 4) return x >= hit[0] && y >= hit[1] && x <= hit[0] + hit[2] && y <= hit[1] + hit[3];
  const dx = x - hit[0];
  const dy = y - hit[1];
  const r = Math.hypot(dx, dy);
  if (r < hit[4] || r > hit[5]) return false;
  let angle = Math.atan2(dx, -dy);
  if (angle < 0) angle += 2 * Math.PI;
  return angle >= hit[2] && angle <= hit[3];
};

/** The panel at a position, or the closest one: -1 for a chart that is not cut in panels. The same rule as ChartScene.PanelAt. */
export function panelAt(plot, x, y) {
  let best = -1;
  let distance = Infinity;
  plot.q?.forEach(([left, top, right, bottom], i) => {
    const d = Math.hypot(Math.max(0, left - x, x - right), Math.max(0, top - y, y - bottom));
    if (d < distance) {
      distance = d;
      best = i;
    }
  });
  return best;
}

/** The group for a position of the drawing, or -1. The same rule as ChartScene.GroupAt. */
export function groupAt(plot, x, y, reach = REACH) {
  const panel = panelAt(plot, x, y);
  let best = -1;
  let distance = Infinity;
  for (let i = plot.g.length - 1; i >= 0; i--) {
    const group = plot.g[i];
    if (panel >= 0 && group.q !== panel) continue;
    const hit = group.p[0].h;
    let d;
    if (plot.f === 'x') d = Math.abs(group.x - x);
    else if (plot.f === 'y') d = Math.abs(group.y - y);
    else if (hit) d = inside(hit, x, y) ? 0 : Infinity;
    else d = Math.hypot(group.x - x, group.y - y);
    if (d < distance) {
      distance = d;
      best = i;
    }
  }
  return plot.f === 'n' && distance > reach ? -1 : best;
}

/** The value of a group nearest to a position, as a place in the group. The same rule as ChartScene.PointAt. */
export function pointAt(group, x, y) {
  const under = group.p.findLastIndex((p) => p.h && inside(p.h, x, y));
  if (under >= 0) return under;
  let best = 0;
  let distance = Infinity;
  group.p.forEach((p, i) => {
    const d = Math.hypot(p.x - x, p.y - y);
    if (d < distance) {
      distance = d;
      best = i;
    }
  });
  return best;
}

/** The group at the same place of the panel before or after this one: above or below, or at the side in a chart read from top to bottom. */
function beside(plot, from, way) {
  const [along, across] = plot.f === 'y' ? [0, 1] : [1, 0];
  const own = plot.g[from].q;
  const filled = [...new Set(plot.g.map((group) => group.q))];
  const off = (panel, side) => plot.q[panel][side] - plot.q[own][side];
  // Panels in a single line have none on that side: the key takes them in order.
  const line = filled.every((panel) => Math.abs(off(panel, along)) < 1);
  const next = filled
    .filter((panel) => (line ? panel - own : off(panel, along)) * way > 0)
    .sort((a, b) => (line ? Math.abs(a - own) - Math.abs(b - own) : Math.abs(off(a, along)) - Math.abs(off(b, along)) || Math.abs(off(a, across)) - Math.abs(off(b, across))))[0];
  if (next === undefined) return from;
  let best = from;
  let distance = Infinity;
  plot.g.forEach((group, i) => {
    if (group.q !== next) return;
    const dx = group.x - plot.g[from].x - off(next, 0);
    const dy = group.y - plot.g[from].y - off(next, 1);
    const d = plot.f === 'x' ? Math.abs(dx) : plot.f === 'y' ? Math.abs(dy) : Math.hypot(dx, dy);
    if (d < distance) {
      distance = d;
      best = i;
    }
  });
  return best;
}

/** The group a key goes to from another one (-1 for none yet), or undefined for a key that does not move. */
export function step(plot, from, key) {
  const last = plot.g.length - 1;
  if (plot.q && from >= 0) {
    const way = (plot.f === 'y' ? ['ArrowLeft', 'ArrowRight'] : ['ArrowUp', 'ArrowDown']).indexOf(key);
    if (way >= 0) return beside(plot, from, way ? 1 : -1);
  }
  switch (key) {
    case 'ArrowRight':
    case 'ArrowDown':
      return Math.min(last, from + 1);
    case 'ArrowLeft':
    case 'ArrowUp':
      return from < 0 ? last : Math.max(0, from - 1);
    case 'Home':
      return 0;
    case 'End':
      return last;
  }
}

/** The tooltip as one sentence, for a screen reader. The same text as ChartFocusGroup.Text. */
export function sentence(group) {
  return (group.t && group.r.length ? group.t + ': ' : group.t) + group.r.map(([label, value]) => (label ? label + ' ' + value : value)).join(', ');
}

/** Where a drawing of `width` by `height` sits in its box: it keeps its proportions and is centered, as SVG does. */
export function fit(box, width, height) {
  const scale = Math.min(box.width / width, box.height / height) || 1;
  return { scale, left: box.left + (box.width - width * scale) / 2, top: box.top + (box.height - height * scale) / 2 };
}

const clamp = (value, low, high) => Math.max(low, Math.min(high, value));

/**
 * The window of an axis ([from, to, least], as shares of all of it) after a gesture: `factor` times larger, and what was at `start` (a share of the plot) now at `end`.
 * It keeps to the axis.
 */
export function grip([from, to, least], factor, start, end = start) {
  const size = clamp((to - from) / factor, least, 1);
  const at = clamp(from + start * (to - from) - end * size, 0, 1 - size);
  return [at, at + size, least];
}

/** Where the drawing of one window goes to show another one, between two sides of the plot: x becomes scale * x + move. */
export function shift([from, to], [a, b], low, high) {
  const scale = (to - from) / (b - a);
  return [scale, low * (1 - scale) + ((from - a) / (b - a)) * (high - low)];
}

/** The corners of a selection by the keyboard: around every value of the groups from one to another, with a pixel to spare. */
export function around(groups) {
  const points = groups.flatMap((group) => group.p);
  const xs = points.map((point) => point.x).concat(groups.map((group) => group.x));
  const ys = points.map((point) => point.y).concat(groups.map((group) => group.y));
  return [Math.min(...xs) - 1, Math.min(...ys) - 1, Math.max(...xs) + 1, Math.max(...ys) + 1];
}

const same = (one, other) => ['x', 'y'].every((axis) => !one[axis] || (Math.abs(one[axis][0] - other[axis][0]) < 1e-6 && Math.abs(one[axis][1] - other[axis][1]) < 1e-6));

function paint(element, color) {
  if (color.startsWith('#')) element.style.setProperty('--kly-plot-color', color);
  else element.setAttribute('data-color', color);
}

function make(name, attributes, className) {
  const element = document.createElementNS(SVG, name);
  for (const [key, value] of Object.entries(attributes)) element.setAttribute(key, value);
  if (className) element.setAttribute('class', className);
  return element;
}

class KlyPlotElement extends (globalThis.HTMLElement ?? class {}) {
  static observedAttributes = ['data-plot', 'data-zoom'];

  #plot = null;
  #active = -1;
  // The group the arrow keys are on. The pointer moves the tooltip and leaves it alone.
  #keyboard = -1;
  #observer = null;
  #reported = null;
  #timer = 0;

  // The part to show that .NET has not drawn yet, or null. One request is out at a time: the next one leaves when its drawing is there.
  #want = null;
  #request = 0;
  #waiting = false;
  #late = null;
  #wheel = 0;
  // The pointers that are down, and what they do: move the drawing or select.
  #pointers = new Map();
  #grab = null;
  #dragged = false;
  // Where a selection by the keyboard starts, and the value to go on from once the drawing has moved.
  #anchor = null;
  #onward = null;

  connectedCallback() {
    this.addEventListener('pointermove', this.#onPointer);
    this.addEventListener('pointerdown', this.#onPointerDown);
    this.addEventListener('pointerup', this.#onPointerUp);
    this.addEventListener('pointercancel', this.#onPointerUp);
    this.addEventListener('pointerleave', this.#onLeave);
    this.addEventListener('click', this.#onClick);
    this.addEventListener('keydown', this.#onKeyDown);
    this.addEventListener('focusout', this.#onFocusOut);
    document.addEventListener('pointerdown', this.#onOutside);
    this.#listen();
    if (typeof ResizeObserver !== 'undefined') {
      this.#observer = new ResizeObserver((entries) => {
        this.#settle();
        this.#onWidth(Math.floor(entries.at(-1).contentRect.width));
      });
      this.#observer.observe(this);
    }
  }

  disconnectedCallback() {
    this.removeEventListener('pointermove', this.#onPointer);
    this.removeEventListener('pointerdown', this.#onPointerDown);
    this.removeEventListener('pointerup', this.#onPointerUp);
    this.removeEventListener('pointercancel', this.#onPointerUp);
    this.#listen(false);
    this.removeEventListener('pointerleave', this.#onLeave);
    this.removeEventListener('click', this.#onClick);
    this.removeEventListener('keydown', this.#onKeyDown);
    this.removeEventListener('focusout', this.#onFocusOut);
    document.removeEventListener('pointerdown', this.#onOutside);
    this.#observer?.disconnect();
    this.#observer = null;
    this.#reported = null;
    clearTimeout(this.#timer);
    this.#rest();
    this.#keyboard = -1;
    this.#hide();
  }

  /** Only a chart that zooms listens to the wheel: the page scrolls faster without. */
  #listen(zooms = this.isConnected && this.hasAttribute('data-zoom')) {
    const change = zooms ? 'addEventListener' : 'removeEventListener';
    this[change]('wheel', this.#onWheel, { passive: false });
    this[change]('dblclick', this.#onDoubleClick);
  }

  attributeChangedCallback(name) {
    if (name === 'data-zoom') {
      this.#listen();
      return;
    }
    const before = this.#plot;
    this.#plot = null;
    if (before && 'n' in before && this.dataset.plot) {
      // The elements of the drawing are being replaced: wait until they all are.
      queueMicrotask(() => this.isConnected && this.#follow(before));
      return;
    }
    if (this.#active < 0) return;
    // Another drawing under an open tooltip: the elements around it are being replaced, so wait until they all are.
    const index = this.#active;
    queueMicrotask(() => {
      if (this.#active !== index) return;
      if (this.isConnected && this.#data && index < this.#data.g.length) this.#show(index);
      else {
        this.#keyboard = -1;
        this.#hide();
      }
    });
  }

  /** After an enhanced navigation merged the HTML of the server over the chart. */
  refresh() {
    this.#plot = null;
    this.#rest();
    this.#keyboard = -1;
    this.#hide();
  }

  get #data() {
    if (!this.#plot && this.dataset.plot) this.#plot = JSON.parse(this.dataset.plot);
    return this.#plot;
  }

  #slot(name) {
    return this.querySelector(`:scope > [data-slot="plot"] [data-slot="${name}"]`);
  }

  get #svg() {
    return this.querySelector(':scope > [data-slot="plot"] > svg');
  }

  /** The place of the drawing on the screen. */
  get #place() {
    const svg = this.#svg;
    const [, , width, height] = svg.getAttribute('viewBox').split(' ').map(Number);
    return fit(svg.getBoundingClientRect(), width, height);
  }

  #at(event) {
    const { scale, left, top } = this.#place;
    return [(event.clientX - left) / scale, (event.clientY - top) / scale];
  }

  #find(event) {
    const svg = this.#svg;
    if (!svg?.contains(event.target) && event.target !== svg) return -1;
    return this.#data ? groupAt(this.#data, ...this.#at(event)) : -1;
  }

  #show(index) {
    const group = this.#data.g[index];
    const tooltip = this.#slot('tooltip');
    const model = this.#slot('tip');
    if (!tooltip || !model) return;
    this.#light(group);
    this.#active = index;

    const [title, row] = model.children;
    const parts = [];
    if (group.t) {
      const line = title.cloneNode(false);
      line.textContent = group.t;
      parts.push(line);
    }
    for (const [label, value, color] of group.r) {
      const line = row.cloneNode(true);
      const [mark, name, text] = line.children;
      if (color) paint(line, color);
      else mark.remove();
      name.textContent = label;
      text.textContent = value;
      parts.push(line);
    }
    tooltip.replaceChildren(...parts);
    // It glides from one group to the next, and appears in its place the first time.
    const glide = tooltip.dataset.state === 'open';
    if (!glide) tooltip.style.transition = 'none';
    tooltip.dataset.state = 'open';
    this.#move(tooltip, group);
    if (!glide) {
      tooltip.getBoundingClientRect();
      tooltip.style.removeProperty('transition');
    }
  }

  /** Beside the group, on the side that has room, and never over it when there is a side for it. */
  #move(tooltip, group) {
    const { scale, left, top } = this.#place;
    const box = tooltip.parentElement.getBoundingClientRect();
    const x = left - box.left + group.x * scale;
    const y = top - box.top + group.y * scale;
    const { offsetWidth: width, offsetHeight: height } = tooltip;
    const gap = 12;
    let tx;
    let ty;
    if (this.#data.f === 'x') {
      tx = x + gap + width <= box.width ? x + gap : x - gap - width;
      ty = y - height / 2;
    } else {
      tx = x - width / 2;
      ty = y - gap - height >= 0 ? y - gap - height : y + gap;
    }
    tx = Math.max(0, Math.min(tx, box.width - width));
    ty = Math.max(0, Math.min(ty, box.height - height));
    tooltip.style.transform = `translate(${Math.round(tx)}px, ${Math.round(ty)}px)`;
  }

  /** The line through the group and the markers of its values, or its shapes alone in full color. */
  #light(group) {
    this.#dim();
    const layer = this.#slot('focus');
    if (!layer) return;
    const { f, q } = this.#data;
    const b = q?.[group.q] ?? this.#data.b;
    const marks = [];
    // A bar shows by itself which group it is of: the line is for values on a line or a surface.
    const marked = group.p.some((point) => point.c);
    if (f === 'x' && marked) marks.push(make('line', { x1: group.x, x2: group.x, y1: b[1], y2: b[3] }, layer.dataset.crosshair));
    if (f === 'y' && marked) marks.push(make('line', { x1: b[0], x2: b[2], y1: group.y, y2: group.y }, layer.dataset.crosshair));
    for (const point of group.p) {
      if (point.c) {
        for (const [r, slot] of [
          [9, 'halo'],
          [5, 'marker'],
        ]) {
          const dot = make('circle', { cx: point.x, cy: point.y, r }, layer.dataset[slot]);
          paint(dot, point.c);
          marks.push(dot);
        }
      }
      for (const shape of this.#svg.querySelectorAll(`[data-point="${point.i}"]`)) shape.setAttribute('data-active', '');
    }
    if (f === 'n' || !marked) this.#svg.setAttribute('data-focused', '');
    layer.replaceChildren(...marks);
  }

  #dim() {
    this.#slot('focus')?.replaceChildren();
    this.#svg?.removeAttribute('data-focused');
    for (const shape of this.#svg?.querySelectorAll('[data-active]') ?? []) shape.removeAttribute('data-active');
  }

  #hide() {
    if (this.#active < 0) return;
    this.#active = -1;
    this.#dim();
    const tooltip = this.#slot('tooltip');
    if (tooltip) tooltip.dataset.state = 'closed';
  }

  /** In another width, an open tooltip follows its group. A closed one gives up its place, which may now be outside the page and make it scroll. */
  #settle() {
    const tooltip = this.#slot('tooltip');
    if (!tooltip) return;
    if (this.#active >= 0 && this.#data) this.#move(tooltip, this.#data.g[this.#active]);
    else tooltip.style.removeProperty('transform');
  }

  #pick(row, series) {
    this.dispatchEvent(new CustomEvent('kly-pick', { bubbles: true, detail: { row, series } }));
  }

  // The first width goes at once. The next ones, while a window is being resized, go when it stops.
  #onWidth(width) {
    if (!this.hasAttribute('data-responsive') || width <= 0) return;
    if (this.#reported !== null && Math.abs(width - this.#reported) < 8) {
      clearTimeout(this.#timer);
      return;
    }
    clearTimeout(this.#timer);
    this.#timer = setTimeout(
      () => {
        this.#reported = width;
        this.dispatchEvent(new CustomEvent('kly-resize', { bubbles: true, detail: { width } }));
      },
      this.#reported === null ? 0 : 120,
    );
  }

  /** The panel at a place of the drawing, as its four sides. */
  #panel(x, y) {
    const plot = this.#data;
    return plot.q?.[panelAt(plot, x, y)] ?? plot.b;
  }

  /** Another drawing of a chart that zooms or selects, which may be the answer to a request. */
  #follow(before) {
    const plot = this.#data;
    if (!plot) return;
    if (this.#waiting && plot.n >= this.#request) {
      this.#waiting = false;
      this.#select(null);
      if (this.#late) {
        const { done } = this.#late;
        this.#late = null;
        this.#ask(done);
      } else if (!this.#grab && !this.#wheel) this.#want = null;
    }
    this.#preview();

    // The groups are those that show: the ones in use are found again by their value.
    const find = (index) => (index < 0 || !before.g[index] ? -1 : plot.g.findIndex((group) => group.p.some((point) => point.i === before.g[index].p[0].i)));
    const active = find(this.#active);
    this.#keyboard = find(this.#keyboard);
    if (this.#want || active < 0) this.#hide();
    else this.#show(active);
    if (this.#onward && !this.#waiting) {
      const { point, key } = this.#onward;
      this.#onward = null;
      const from = plot.g.findIndex((group) => group.p.some((own) => own.i === point));
      if (from >= 0) this.#go(step(plot, from, key));
    }
  }

  /** Asks .NET for the part to show. `done`: the gesture is over. */
  #ask(done) {
    if (this.#waiting) {
      this.#late = { done };
      return;
    }
    const { x, y } = this.#want;
    this.#waiting = true;
    this.#request++;
    this.dispatchEvent(
      new CustomEvent('kly-view', {
        bubbles: true,
        detail: { left: x?.[0] ?? null, right: x?.[1] ?? null, top: y?.[0] ?? null, bottom: y?.[1] ?? null, request: this.#request, done },
      }),
    );
  }

  /** Shows another part: at once by moving the drawing, then for good. False when there is nothing more to show that way. */
  #view(want, done) {
    if (same(want, this.#want ?? this.#data.z)) return false;
    this.#want = want;
    this.#preview();
    this.#ask(done);
    return true;
  }

  /** The end of a gesture: the last part it asked for is the one to say. */
  #settled() {
    if (this.#want) this.#ask(true);
  }

  /** Moves the drawing to the part wanted, or puts it back in its place. */
  #preview() {
    const svg = this.#svg;
    const plot = this.#data;
    if (!svg || !plot?.z) return;
    const want = this.#want;
    svg.toggleAttribute('data-moving', want !== null);
    for (const layer of svg.querySelectorAll(':scope > [data-layer]')) {
      const [left, top, right, bottom] = plot.q?.[layer.dataset.panel ?? 0] ?? plot.b;
      const [sx, mx] = want?.x ? shift(plot.z.x, want.x, left, right) : [1, 0];
      const [sy, my] = want?.y ? shift(plot.z.y, want.y, top, bottom) : [1, 0];
      const moved = layer.querySelector(':scope > g > [data-move]');
      if (moved) {
        const cut = moved.parentElement;
        if (want) moved.setAttribute('transform', `matrix(${sx} 0 0 ${sy} ${mx} ${my})`);
        else moved.removeAttribute('transform');
        if (cut.dataset.clip) {
          if (want) cut.setAttribute('clip-path', cut.dataset.clip);
          else cut.removeAttribute('clip-path');
        }
      }
      for (const tick of layer.querySelectorAll(':scope > g > [data-tick], :scope > [data-tick]')) {
        const across = tick.dataset.tick === 'x';
        const mark = tick.firstElementChild;
        const at = Number(mark.getAttribute(across ? (mark.localName === 'line' ? 'x1' : 'x') : mark.localName === 'line' ? 'y1' : 'y'));
        const to = across ? sx * at + mx : sy * at + my;
        const [low, high] = across ? [left, right] : [top, bottom];
        if (!want) {
          tick.removeAttribute('transform');
          tick.removeAttribute('visibility');
          continue;
        }
        tick.setAttribute('transform', across ? `translate(${to - at} 0)` : `translate(0 ${to - at})`);
        tick.setAttribute('visibility', to < low - 1 || to > high + 1 ? 'hidden' : 'inherit');
      }
    }
  }

  /** Draws the selection under way, or removes it. */
  #select(corners) {
    const svg = this.#svg;
    const layer = this.#slot('focus');
    if (!svg || !layer) return;
    layer.querySelector('[data-selecting]')?.remove();
    for (const drawn of svg.querySelectorAll(':scope > [data-layer="brush"]')) drawn.style.display = corners ? 'none' : '';
    if (!corners) return;
    const [x1, y1, x2, y2] = corners;
    const [left, top, right, bottom] = this.#panel(x1, y1);
    const across = this.#data.s.includes('x') ? [clamp(Math.min(x1, x2), left, right), clamp(Math.max(x1, x2), left, right)] : [left, right];
    const along = this.#data.s.includes('y') ? [clamp(Math.min(y1, y2), top, bottom), clamp(Math.max(y1, y2), top, bottom)] : [top, bottom];
    layer.append(make('rect', { 'data-selecting': '', 'data-color': 'primary', x: across[0], y: along[0], width: across[1] - across[0], height: along[1] - along[0] }, layer.dataset.selection));
  }

  #brush(corners) {
    this.#waiting = true;
    this.#request++;
    const [x1, y1, x2, y2] = corners ?? [0, 0, 0, 0];
    this.dispatchEvent(new CustomEvent('kly-brush', { bubbles: true, detail: { x1, y1, x2, y2, clear: corners === null, request: this.#request } }));
  }

  /** Forgets every gesture. */
  #rest() {
    clearTimeout(this.#wheel);
    this.#wheel = 0;
    this.#pointers.clear();
    [this.#want, this.#late, this.#grab, this.#anchor, this.#onward] = [null, null, null, null, null];
    this.#waiting = false;
    if (this.#svg) {
      this.#select(null);
      this.#preview();
    }
  }

  /** Zooms around a place of the drawing, or around the middle. */
  #zoom(factor, place, done) {
    const plot = this.#data;
    const now = this.#want ?? plot.z;
    const [left, top, right, bottom] = place ? this.#panel(...place) : plot.b;
    const [x, y] = place ? [clamp((place[0] - left) / (right - left), 0, 1), clamp((place[1] - top) / (bottom - top), 0, 1)] : [0.5, 0.5];
    return this.#view({ x: now.x && grip(now.x, factor, x), y: now.y && grip(now.y, factor, y) }, done);
  }

  /** Moves by a share of what shows. */
  #pan(axis, share) {
    const now = this.#want ?? this.#data.z;
    return now[axis] ? this.#view({ ...now, [axis]: grip(now[axis], 1, share, 0) }, true) : false;
  }

  #onWheel = (event) => {
    // The wheel scrolls the page until the reader says they mean the chart: with a key, or by going into it. Two fingers on a touchpad are a wheel with Ctrl.
    const meant = event.ctrlKey || event.metaKey;
    if (!this.#data?.z || !this.#svg.contains(event.target) || (!meant && !this.contains(document.activeElement))) return;
    const lines = event.deltaMode === 1 ? 16 : event.deltaMode === 2 ? 320 : 1;
    const factor = 2 ** clamp(-event.deltaY * lines * (meant ? 0.01 : 0.002), -0.5, 0.5);
    clearTimeout(this.#wheel);
    this.#wheel = setTimeout(() => {
      this.#wheel = 0;
      this.#settled();
    }, 200);
    const moved = this.#zoom(factor, this.#at(event), false);
    if (moved) this.#hide();
    // At the end of the zoom the page scrolls again, unless it would be the browser that zooms.
    if (moved || meant) event.preventDefault();
  };

  #onDoubleClick = (event) => {
    if (this.#data?.z && this.#svg.contains(event.target)) this.#zoom(1e-9, null, true);
  };

  #onPointerDown = (event) => {
    this.#dragged = false;
    this.#onPointer(event);
    const plot = this.#data;
    if (!plot || (!plot.z && !plot.s) || event.button !== 0 || !this.#svg.contains(event.target)) return;
    this.#pointers.set(event.pointerId, this.#at(event));
    if (this.#pointers.size > 2) return;
    if (this.#pointers.size === 2) {
      this.#select(null);
      // Two fingers: a third thing than a tap and a drag, for the chart only when it zooms.
      this.#grab = plot.z ? { kind: 'pinch', from: [...this.#pointers.values()], view: this.#want ?? plot.z } : null;
      for (const id of this.#pointers.keys()) this.#svg.setPointerCapture(id);
      return;
    }
    const view = this.#want ?? plot.z;
    const moves = view && [view.x, view.y].some((axis) => axis && axis[1] - axis[0] < 1 - 1e-6);
    // A chart that shows everything has nowhere to move to: a finger that slides over it reads its values.
    const kind = plot.s && !(moves && event.shiftKey) ? 'brush' : moves ? 'pan' : null;
    this.#grab = kind && { kind, from: [this.#at(event)], view };
  };

  #drag(event) {
    const grab = this.#grab;
    const place = this.#at(event);
    this.#pointers.set(event.pointerId, place);
    if (!grab) return;
    if (!this.#dragged) {
      const from = grab.kind === 'pinch' ? null : grab.from[0];
      if (from && Math.hypot(place[0] - from[0], place[1] - from[1]) < DRAG) return;
      this.#dragged = true;
      this.#svg.setPointerCapture(event.pointerId);
    }
    this.#hide();
    if (grab.kind === 'brush') {
      this.#select([...grab.from[0], ...place]);
      return;
    }
    const [left, top, right, bottom] = this.#panel(...grab.from[0]);
    const now = [...this.#pointers.values()];
    const middle = (points, side) => points.reduce((sum, point) => sum + point[side], 0) / points.length;
    const apart = ([a, b]) => Math.max(10, Math.hypot(a[0] - b[0], a[1] - b[1]));
    const factor = grab.kind === 'pinch' && now.length > 1 ? apart(now) / apart(grab.from) : 1;
    const { x, y } = grab.view;
    this.#view(
      {
        x: x && grip(x, factor, (middle(grab.from, 0) - left) / (right - left), (middle(now, 0) - left) / (right - left)),
        y: y && grip(y, factor, (middle(grab.from, 1) - top) / (bottom - top), (middle(now, 1) - top) / (bottom - top)),
      },
      false,
    );
  }

  #onPointerUp = (event) => {
    if (!this.#pointers.delete(event.pointerId)) return;
    const grab = this.#grab;
    // A finger that stays after a pinch does nothing more.
    this.#grab = null;
    if (!grab) return;
    if (grab.kind !== 'brush') {
      this.#settled();
      return;
    }
    // The browser took the gesture over, to scroll the page.
    if (event.type === 'pointercancel') this.#select(null);
    else if (this.#dragged) this.#brush([...grab.from[0], ...this.#at(event)]);
    // A click beside a selection clears it.
    else if (this.#data?.k) this.#brush(null);
  };

  #onPointer = (event) => {
    if (this.#pointers.has(event.pointerId)) this.#drag(event);
    // The places are those of another part until .NET answers.
    if (this.#want || (this.#grab && this.#dragged)) return;
    const index = this.#find(event);
    if (index < 0) this.#back();
    else if (index !== this.#active) this.#show(index);
  };

  #onLeave = (event) => {
    // A finger that lifts leaves the tooltip there to be read: a tap elsewhere closes it.
    if (event.pointerType !== 'touch') this.#back();
  };

  #onOutside = (event) => {
    if (!this.contains(event.target)) this.#hide();
  };

  /** Without the pointer, the tooltip goes back to the group the arrow keys are on. */
  #back() {
    if (this.#keyboard >= 0 && this.#data && this.#keyboard < this.#data.g.length) this.#show(this.#keyboard);
    else this.#hide();
  }

  #onClick = (event) => {
    // The end of a drag is not a pick.
    if (this.#dragged || !this.hasAttribute('data-selectable')) return;
    const index = this.#find(event);
    if (index >= 0) this.#pick(index, pointAt(this.#data.g[index], ...this.#at(event)));
  };

  #onFocusOut = (event) => {
    if (this.contains(event.relatedTarget)) return;
    this.#keyboard = -1;
    this.#anchor = null;
    this.#hide();
  };

  /** The keys of a chart that zooms or selects. True when the key was one of them. */
  #onViewKey(event) {
    const plot = this.#data;
    const from = plot.g[this.#keyboard];
    if (plot.z) {
      const place = from && [from.x, from.y];
      switch (event.key) {
        case '+':
        case '=':
          this.#zoom(ZOOM, place, true);
          return true;
        case '-':
        case '_':
          this.#zoom(1 / ZOOM, place, true);
          return true;
        case '0':
          this.#zoom(1e-9, null, true);
          return true;
        case 'PageUp':
        case 'PageDown':
          // Up and down with Shift, or when it is the only way the chart moves. The page scrolls when the chart cannot.
          return this.#pan(plot.z.y && (event.shiftKey || !plot.z.x) ? 'y' : 'x', event.key === 'PageUp' ? -0.5 : 0.5);
      }
      // The last value that shows is not the last one of the chart.
      const way = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 }[event.key];
      const next = way && from && !event.shiftKey && !plot.q ? step(plot, this.#keyboard, event.key) : undefined;
      if (next === this.#keyboard && next !== undefined && this.#pan(plot.f === 'y' ? 'y' : 'x', way * 0.5)) {
        this.#onward = { point: from.p[0].i, key: event.key };
        return true;
      }
    }
    if (plot.s) {
      if (event.key === 'Escape' && plot.k) {
        this.#anchor = null;
        this.#brush(null);
        return true;
      }
      if (event.shiftKey && event.key.startsWith('Arrow')) {
        const next = from ? step(plot, this.#keyboard, event.key) : Math.max(0, this.#active);
        const start = plot.g.findIndex((group) => group.p[0].i === this.#anchor);
        const anchor = start >= 0 ? start : from ? this.#keyboard : next;
        // A selection stays in its panel.
        if (!plot.g[next] || plot.g[next].q !== plot.g[anchor].q) return true;
        this.#anchor = plot.g[anchor].p[0].i;
        this.#keyboard = next;
        this.#show(next);
        this.#brush(around(plot.g.slice(Math.min(anchor, next), Math.max(anchor, next) + 1)));
        return true;
      }
      if (event.key.startsWith('Arrow') || event.key === 'Home' || event.key === 'End') this.#anchor = null;
    }
    return false;
  }

  /** Puts the arrow keys on a group, and says it. */
  #go(index) {
    this.#keyboard = index;
    this.#show(index);
    const status = this.#slot('status');
    if (status) status.textContent = sentence(this.#data.g[index]);
  }

  #onKeyDown = (event) => {
    if (event.target !== this.querySelector(':scope > [data-slot="plot"]') || event.altKey || event.ctrlKey || event.metaKey || !this.#data) return;
    if (this.#onViewKey(event)) {
      event.preventDefault();
      event.stopPropagation();
      return;
    }
    switch (event.key) {
      case 'Enter':
      case ' ':
        if (this.#keyboard < 0 || !this.hasAttribute('data-selectable')) return;
        event.preventDefault();
        this.#pick(this.#keyboard, -1);
        return;
      case 'Escape':
        // With no tooltip open, Escape belongs to what surrounds the chart, such as a dialog.
        if (this.#active < 0) return;
        event.preventDefault();
        event.stopPropagation();
        this.#keyboard = -1;
        this.#hide();
        return;
    }
    const next = step(this.#data, this.#keyboard >= 0 ? this.#keyboard : this.#active, event.key);
    if (next === undefined || !this.#data.g[next]) return;
    event.preventDefault();
    this.#go(next);
  };
}

if (globalThis.customElements && !customElements.get('kly-plot')) customElements.define('kly-plot', KlyPlotElement);

let registered = false;
export function afterStarted(blazor) {
  if (registered) return;
  registered = true;
  blazor.registerCustomEventType('klypick', {
    browserEventName: 'kly-pick',
    createEventArgs: (event) => ({ row: event.detail.row, series: event.detail.series }),
  });
  blazor.registerCustomEventType('klyview', { browserEventName: 'kly-view', createEventArgs: (event) => event.detail });
  blazor.registerCustomEventType('klybrush', { browserEventName: 'kly-brush', createEventArgs: (event) => event.detail });
  blazor.registerCustomEventType('klyresize', {
    browserEventName: 'kly-resize',
    createEventArgs: (event) => ({ width: event.detail.width }),
  });
}
export const afterWebStarted = afterStarted;

export function beforeStart() {
  if (typeof globalThis.Blazor?.registerCustomEventType === 'function') afterStarted(globalThis.Blazor);
}
