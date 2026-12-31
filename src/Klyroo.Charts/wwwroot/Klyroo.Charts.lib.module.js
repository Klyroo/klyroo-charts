// The browser part of KlyPlot: the tooltip, the arrow keys, the picks and the width. Blazor loads this module by its name. The drawing, the texts
// and the numbers come from .NET (data-plot, written by PlotPayload.cs): nothing here goes to the server but a pick and a width.

const SVG = 'http://www.w3.org/2000/svg';
const REACH = 40;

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
  static observedAttributes = ['data-plot'];

  #plot = null;
  #active = -1;
  // The group the arrow keys are on. The pointer moves the tooltip and leaves it alone.
  #keyboard = -1;
  #observer = null;
  #reported = null;
  #timer = 0;

  connectedCallback() {
    this.addEventListener('pointermove', this.#onPointer);
    this.addEventListener('pointerdown', this.#onPointer);
    this.addEventListener('pointerleave', this.#onLeave);
    this.addEventListener('click', this.#onClick);
    this.addEventListener('keydown', this.#onKeyDown);
    this.addEventListener('focusout', this.#onFocusOut);
    document.addEventListener('pointerdown', this.#onOutside);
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
    this.removeEventListener('pointerdown', this.#onPointer);
    this.removeEventListener('pointerleave', this.#onLeave);
    this.removeEventListener('click', this.#onClick);
    this.removeEventListener('keydown', this.#onKeyDown);
    this.removeEventListener('focusout', this.#onFocusOut);
    document.removeEventListener('pointerdown', this.#onOutside);
    this.#observer?.disconnect();
    this.#observer = null;
    this.#reported = null;
    clearTimeout(this.#timer);
    this.#keyboard = -1;
    this.#hide();
  }

  attributeChangedCallback() {
    this.#plot = null;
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

  #onPointer = (event) => {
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
    if (!this.hasAttribute('data-selectable')) return;
    const index = this.#find(event);
    if (index >= 0) this.#pick(index, pointAt(this.#data.g[index], ...this.#at(event)));
  };

  #onFocusOut = (event) => {
    if (this.contains(event.relatedTarget)) return;
    this.#keyboard = -1;
    this.#hide();
  };

  #onKeyDown = (event) => {
    if (event.target !== this.querySelector(':scope > [data-slot="plot"]') || event.altKey || event.ctrlKey || event.metaKey || !this.#data) return;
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
    if (next === undefined) return;
    event.preventDefault();
    this.#keyboard = next;
    this.#show(next);
    const status = this.#slot('status');
    if (status) status.textContent = sentence(this.#data.g[next]);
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
  blazor.registerCustomEventType('klyresize', {
    browserEventName: 'kly-resize',
    createEventArgs: (event) => ({ width: event.detail.width }),
  });
}
export const afterWebStarted = afterStarted;

export function beforeStart() {
  if (typeof globalThis.Blazor?.registerCustomEventType === 'function') afterStarted(globalThis.Blazor);
}
