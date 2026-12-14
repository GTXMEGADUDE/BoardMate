/*
 * BoardMate Room Plan
 * Draws room plans made of shapes: walls, doors, windows, beds, niches, cabinets and more.
 *
 *   RoomPlan.render(element, plan, beds)  -> read-only drawing (room details, room map, tenant portal)
 *   RoomPlan.designer(options)            -> drag-and-drop designer used by the owner
 *
 * All sizes are in centimeters. A shape looks like:
 *   { id, type, x, y, w, h, r, label, fill, bedId, bedId2 }
 * (x, y) is the center of the shape and r is the rotation in degrees.
 */
(function (window, document) {
    'use strict';

    var SVG_NS = 'http://www.w3.org/2000/svg';

    // ---------------------------------------------------------------- shape library
    var LIBRARY = {
        wall:      { name: 'Wall',            group: 'Structure',  w: 300, h: 15 },
        partition: { name: 'Partition',       group: 'Structure',  w: 200, h: 10 },
        door:      { name: 'Door',            group: 'Structure',  w: 90,  h: 90 },
        window:    { name: 'Window',          group: 'Structure',  w: 120, h: 15 },
        area:      { name: 'Floor Area',      group: 'Structure',  w: 200, h: 150 },
        stairs:    { name: 'Stairs',          group: 'Structure',  w: 100, h: 250 },
        bed:       { name: 'Single Bed',      group: 'Beds',       w: 95,  h: 190 },
        bunk:      { name: 'Double-Deck Bed', group: 'Beds',       w: 90,  h: 195 },
        niche:     { name: 'Niche',           group: 'Storage',    w: 80,  h: 25 },
        cabinet:   { name: 'Cabinet',         group: 'Storage',    w: 80,  h: 45 },
        wardrobe:  { name: 'Wardrobe',        group: 'Storage',    w: 120, h: 60 },
        shelf:     { name: 'Shelf',           group: 'Storage',    w: 90,  h: 30 },
        locker:    { name: 'Locker',          group: 'Storage',    w: 40,  h: 45 },
        desk:      { name: 'Study Table',     group: 'Furniture',  w: 110, h: 55 },
        table:     { name: 'Round Table',     group: 'Furniture',  w: 80,  h: 80 },
        chair:     { name: 'Chair',           group: 'Furniture',  w: 45,  h: 45 },
        toilet:    { name: 'Toilet',          group: 'Bathroom',   w: 40,  h: 65 },
        sink:      { name: 'Sink',            group: 'Bathroom',   w: 50,  h: 40 },
        shower:    { name: 'Shower',          group: 'Bathroom',   w: 90,  h: 90 },
        fan:       { name: 'Electric Fan',    group: 'Appliances', w: 50,  h: 50 },
        aircon:    { name: 'Aircon',          group: 'Appliances', w: 80,  h: 22 },
        ref:       { name: 'Refrigerator',    group: 'Appliances', w: 65,  h: 65 },
        outlet:    { name: 'Outlet',          group: 'Appliances', w: 18,  h: 18 },
        light:     { name: 'Light',           group: 'Appliances', w: 30,  h: 30 },
        text:      { name: 'Text Label',      group: 'Annotation', w: 120, h: 28 },
        rect:      { name: 'Rectangle',       group: 'Annotation', w: 100, h: 60 },
        circle:    { name: 'Circle',          group: 'Annotation', w: 60,  h: 60 }
    };

    var GROUPS = ['Structure', 'Beds', 'Storage', 'Furniture', 'Bathroom', 'Appliances', 'Annotation'];

    var COLORS = {
        line: '#334155',
        wall: '#334155',
        partition: '#94a3b8',
        wood: '#f6eedc',
        white: '#ffffff',
        text: '#1e293b',
        floor: '#fdfdfb',
        status: {
            Available: { fill: '#dcfce7', stroke: '#16a34a' },
            Reserved:  { fill: '#fef3c7', stroke: '#d97706' },
            Occupied:  { fill: '#fee2e2', stroke: '#dc2626' },
            Mine:      { fill: '#e0e7ff', stroke: '#4f46e5' }
        }
    };

    var idCounter = 0;
    function newId() {
        idCounter++;
        return 's' + Date.now().toString(36) + idCounter;
    }

    function el(tag, attrs, parent) {
        var node = document.createElementNS(SVG_NS, tag);
        if (attrs) {
            Object.keys(attrs).forEach(function (key) {
                if (attrs[key] !== undefined && attrs[key] !== null) node.setAttribute(key, attrs[key]);
            });
        }
        if (parent) parent.appendChild(node);
        return node;
    }

    function round(value, digits) {
        var f = Math.pow(10, digits || 0);
        return Math.round(value * f) / f;
    }

    function normalize(s) {
        var def = LIBRARY[s.type] || LIBRARY.rect;
        return {
            id: s.id || newId(),
            type: LIBRARY[s.type] ? s.type : 'rect',
            x: Number(s.x) || 0,
            y: Number(s.y) || 0,
            w: Math.max(5, Number(s.w) || def.w),
            h: Math.max(5, Number(s.h) || def.h),
            r: ((Number(s.r) || 0) % 360 + 360) % 360,
            label: s.label || '',
            fill: s.fill || '',
            bedId: s.bedId ? Number(s.bedId) : null,
            bedId2: s.bedId2 ? Number(s.bedId2) : null,
            auto: !!s.auto
        };
    }

    function bedStyle(info) {
        if (!info) return null;
        if (info.isMine) return COLORS.status.Mine;
        return COLORS.status[info.status] || null;
    }

    // A block of upright text lines centered on (x, y) inside a rotated shape
    function labelBlock(g, lines, x, y, rotation) {
        lines = lines.filter(function (l) { return l && l.text; });
        if (lines.length === 0) return;

        var block = el('g', { transform: 'translate(' + x + ' ' + y + ') rotate(' + (-rotation) + ')' }, g);
        var total = lines.reduce(function (sum, l) { return sum + l.size * 1.25; }, 0);
        var cursor = -total / 2;

        lines.forEach(function (l) {
            var t = el('text', {
                x: 0,
                y: cursor + l.size * 0.625,
                'font-size': l.size,
                'font-weight': l.bold ? 600 : 400,
                'text-anchor': 'middle',
                'dominant-baseline': 'central',
                fill: l.fill || COLORS.text,
                class: 'rp-label'
            }, block);
            t.textContent = l.text;
            cursor += l.size * 1.25;
        });
    }

    // ---------------------------------------------------------------- drawing
    // ctx = { beds: {id: info}, icon: bool, showOccupants: bool }
    function drawShape(parent, s, ctx) {
        var g = el('g', {
            class: 'rp-shape rp-' + s.type,
            'data-id': s.id,
            transform: 'translate(' + s.x + ' ' + s.y + ') rotate(' + (s.r || 0) + ')'
        }, parent);

        var w = s.w, h = s.h, x0 = -w / 2, y0 = -h / 2, r = s.r || 0;
        var fs = Math.max(7, Math.min(18, Math.min(w, h) * 0.22));
        var line = COLORS.line;
        var showText = !ctx.icon;
        var fillOr = function (color) { return s.fill || color; };
        var title = null;

        // invisible area so thin shapes (doors, lines) are easy to click
        el('rect', { x: x0, y: y0, width: w, height: h, fill: 'transparent', class: 'rp-hit' }, g);

        switch (s.type) {
            case 'wall':
                el('rect', { x: x0, y: y0, width: w, height: h, fill: fillOr(COLORS.wall) }, g);
                break;

            case 'partition':
                el('rect', { x: x0, y: y0, width: w, height: h, fill: fillOr(COLORS.partition) }, g);
                break;

            case 'window':
                el('rect', { x: x0, y: y0, width: w, height: h, fill: fillOr('#e0f2fe'), stroke: '#0284c7', 'stroke-width': 1.25 }, g);
                el('line', { x1: x0, y1: 0, x2: x0 + w, y2: 0, stroke: '#0284c7', 'stroke-width': 1 }, g);
                break;

            case 'door':
                // opening in the wall below the door
                el('rect', { x: x0, y: y0 + h, width: w, height: 15, fill: COLORS.floor }, g);
                el('line', { x1: x0, y1: y0 + h, x2: x0, y2: y0 + h + 15, stroke: line, 'stroke-width': 1 }, g);
                el('line', { x1: x0 + w, y1: y0 + h, x2: x0 + w, y2: y0 + h + 15, stroke: line, 'stroke-width': 1 }, g);
                // door leaf and swing
                el('path', { d: 'M ' + x0 + ' ' + y0 + ' A ' + w + ' ' + h + ' 0 0 1 ' + (x0 + w) + ' ' + (y0 + h), fill: 'none', stroke: line, 'stroke-width': 1, 'stroke-dasharray': '4 3' }, g);
                el('rect', { x: x0, y: y0, width: Math.max(3, w * 0.05), height: h, fill: fillOr(COLORS.wood), stroke: line, 'stroke-width': 1.25 }, g);
                break;

            case 'area':
                el('rect', { x: x0, y: y0, width: w, height: h, fill: fillOr('#f1f5f9'), stroke: '#94a3b8', 'stroke-width': 1.25, 'stroke-dasharray': '6 4' }, g);
                if (showText) labelBlock(g, [{ text: s.label, size: fs, bold: true }], 0, 0, r);
                break;

            case 'stairs':
                el('rect', { x: x0, y: y0, width: w, height: h, fill: fillOr(COLORS.white), stroke: line, 'stroke-width': 1.25 }, g);
                for (var sy = y0 + 25; sy < y0 + h; sy += 25) {
                    el('line', { x1: x0, y1: sy, x2: x0 + w, y2: sy, stroke: line, 'stroke-width': 0.75 }, g);
                }
                el('path', { d: 'M 0 ' + (y0 + h - 10) + ' L 0 ' + (y0 + 12) + ' M -8 ' + (y0 + 24) + ' L 0 ' + (y0 + 12) + ' L 8 ' + (y0 + 24), fill: 'none', stroke: line, 'stroke-width': 1.25 }, g);
                break;

            case 'bed':
                title = drawBed(g, s, ctx, x0, y0, w, h, r);
                break;

            case 'bunk':
                title = drawBunk(g, s, ctx, x0, y0, w, h, r);
                break;

            case 'niche':
                el('rect', { x: x0, y: y0, width: w, height: h, fill: fillOr(COLORS.wood), stroke: line, 'stroke-width': 1.25 }, g);
                var inset = Math.min(4, w * 0.1, h * 0.15);
                el('rect', { x: x0 + inset, y: y0 + inset, width: w - inset * 2, height: h - inset * 2, fill: 'none', stroke: '#a16207', 'stroke-width': 0.75, 'stroke-dasharray': '3 2' }, g);
                if (showText) labelBlock(g, [{ text: s.label, size: Math.min(fs, 11) }], 0, 0, r);
                break;

            case 'cabinet':
                el('rect', { x: x0, y: y0, width: w, height: h, fill: fillOr(COLORS.wood), stroke: line, 'stroke-width': 1.25 }, g);
                el('line', { x1: 0, y1: y0, x2: 0, y2: y0 + h, stroke: line, 'stroke-width': 1 }, g);
                el('circle', { cx: -4, cy: 0, r: 1.8, fill: line }, g);
                el('circle', { cx: 4, cy: 0, r: 1.8, fill: line }, g);
                if (showText) labelBlock(g, [{ text: s.label, size: Math.min(fs, 11) }], 0, y0 + h * 0.28, r);
                break;

            case 'wardrobe':
                el('rect', { x: x0, y: y0, width: w, height: h, fill: fillOr(COLORS.wood), stroke: line, 'stroke-width': 1.25 }, g);
                el('line', { x1: x0 + 6, y1: 0, x2: x0 + w - 6, y2: 0, stroke: line, 'stroke-width': 1, 'stroke-dasharray': '5 3' }, g);
                for (var hx = x0 + 14; hx < x0 + w - 8; hx += 14) {
                    el('line', { x1: hx, y1: -h * 0.28, x2: hx, y2: h * 0.28, stroke: '#a8a29e', 'stroke-width': 0.75 }, g);
                }
                if (showText) labelBlock(g, [{ text: s.label, size: Math.min(fs, 11) }], 0, 0, r);
                break;

            case 'shelf':
                el('rect', { x: x0, y: y0, width: w, height: h, fill: fillOr(COLORS.wood), stroke: line, 'stroke-width': 1.25 }, g);
                el('line', { x1: x0, y1: y0 + h / 3, x2: x0 + w, y2: y0 + h / 3, stroke: line, 'stroke-width': 0.75 }, g);
                el('line', { x1: x0, y1: y0 + h * 2 / 3, x2: x0 + w, y2: y0 + h * 2 / 3, stroke: line, 'stroke-width': 0.75 }, g);
                break;

            case 'locker':
                el('rect', { x: x0, y: y0, width: w, height: h, fill: fillOr('#e2e8f0'), stroke: line, 'stroke-width': 1.25 }, g);
                el('line', { x1: 0, y1: y0, x2: 0, y2: y0 + h, stroke: line, 'stroke-width': 1 }, g);
                el('line', { x1: x0 + w * 0.15, y1: y0 + h * 0.25, x2: x0 + w * 0.35, y2: y0 + h * 0.25, stroke: line, 'stroke-width': 1 }, g);
                el('line', { x1: w * 0.15, y1: y0 + h * 0.25, x2: w * 0.35, y2: y0 + h * 0.25, stroke: line, 'stroke-width': 1 }, g);
                break;

            case 'desk':
                el('rect', { x: x0, y: y0, width: w, height: h, rx: 2, fill: fillOr(COLORS.wood), stroke: line, 'stroke-width': 1.25 }, g);
                el('line', { x1: x0 + 4, y1: y0 + 6, x2: x0 + w - 4, y2: y0 + 6, stroke: '#a8a29e', 'stroke-width': 0.75 }, g);
                if (showText) labelBlock(g, [{ text: s.label, size: Math.min(fs, 11) }], 0, 3, r);
                break;

            case 'table':
                el('ellipse', { cx: 0, cy: 0, rx: w / 2, ry: h / 2, fill: fillOr(COLORS.wood), stroke: line, 'stroke-width': 1.25 }, g);
                if (showText) labelBlock(g, [{ text: s.label, size: Math.min(fs, 11) }], 0, 0, r);
                break;

            case 'chair':
                el('rect', { x: x0 + w * 0.1, y: y0 + h * 0.22, width: w * 0.8, height: h * 0.72, rx: 4, fill: fillOr(COLORS.white), stroke: line, 'stroke-width': 1.25 }, g);
                el('rect', { x: x0 + w * 0.04, y: y0, width: w * 0.92, height: h * 0.2, rx: 3, fill: '#cbd5e1', stroke: line, 'stroke-width': 1 }, g);
                break;

            case 'toilet':
                el('rect', { x: x0 + w * 0.05, y: y0, width: w * 0.9, height: h * 0.28, rx: 3, fill: fillOr(COLORS.white), stroke: line, 'stroke-width': 1.25 }, g);
                el('ellipse', { cx: 0, cy: y0 + h * 0.64, rx: w * 0.42, ry: h * 0.34, fill: fillOr(COLORS.white), stroke: line, 'stroke-width': 1.25 }, g);
                el('ellipse', { cx: 0, cy: y0 + h * 0.66, rx: w * 0.26, ry: h * 0.2, fill: 'none', stroke: line, 'stroke-width': 0.75 }, g);
                break;

            case 'sink':
                el('rect', { x: x0, y: y0, width: w, height: h, rx: 4, fill: fillOr(COLORS.white), stroke: line, 'stroke-width': 1.25 }, g);
                el('ellipse', { cx: 0, cy: h * 0.06, rx: w * 0.34, ry: h * 0.3, fill: '#f1f5f9', stroke: line, 'stroke-width': 1 }, g);
                el('circle', { cx: 0, cy: h * 0.06, r: 1.8, fill: line }, g);
                el('line', { x1: 0, y1: y0 + 2, x2: 0, y2: y0 + h * 0.2, stroke: line, 'stroke-width': 1.5 }, g);
                break;

            case 'shower':
                el('rect', { x: x0, y: y0, width: w, height: h, fill: fillOr('#f0f9ff'), stroke: line, 'stroke-width': 1.25 }, g);
                el('line', { x1: x0, y1: y0, x2: x0 + w, y2: y0 + h, stroke: '#94a3b8', 'stroke-width': 0.75 }, g);
                el('line', { x1: x0 + w, y1: y0, x2: x0, y2: y0 + h, stroke: '#94a3b8', 'stroke-width': 0.75 }, g);
                el('circle', { cx: 0, cy: 0, r: Math.min(w, h) * 0.06, fill: COLORS.white, stroke: line, 'stroke-width': 1 }, g);
                break;

            case 'fan':
                var fr = Math.min(w, h) / 2;
                el('circle', { cx: 0, cy: 0, r: fr, fill: fillOr(COLORS.white), stroke: line, 'stroke-width': 1.25 }, g);
                [0, 120, 240].forEach(function (angle) {
                    el('ellipse', { cx: 0, cy: -fr * 0.45, rx: fr * 0.18, ry: fr * 0.4, fill: '#cbd5e1', stroke: line, 'stroke-width': 0.75, transform: 'rotate(' + angle + ')' }, g);
                });
                el('circle', { cx: 0, cy: 0, r: fr * 0.12, fill: line }, g);
                break;

            case 'aircon':
                el('rect', { x: x0, y: y0, width: w, height: h, rx: 3, fill: fillOr('#f8fafc'), stroke: line, 'stroke-width': 1.25 }, g);
                el('line', { x1: x0 + 4, y1: h * 0.25, x2: x0 + w - 4, y2: h * 0.25, stroke: '#94a3b8', 'stroke-width': 0.75 }, g);
                if (showText) labelBlock(g, [{ text: 'AC', size: Math.min(h * 0.45, 12), bold: true }], 0, -h * 0.08, r);
                break;

            case 'ref':
                el('rect', { x: x0, y: y0, width: w, height: h, rx: 3, fill: fillOr('#f8fafc'), stroke: line, 'stroke-width': 1.25 }, g);
                el('line', { x1: x0, y1: y0 + h * 0.3, x2: x0 + w, y2: y0 + h * 0.3, stroke: line, 'stroke-width': 0.75 }, g);
                if (showText) labelBlock(g, [{ text: 'REF', size: Math.min(fs, 11), bold: true }], 0, h * 0.12, r);
                break;

            case 'outlet':
                var or = Math.min(w, h) / 2;
                el('circle', { cx: 0, cy: 0, r: or, fill: fillOr(COLORS.white), stroke: line, 'stroke-width': 1.25 }, g);
                el('line', { x1: -or * 0.35, y1: -or * 0.4, x2: -or * 0.35, y2: or * 0.4, stroke: line, 'stroke-width': 1.25 }, g);
                el('line', { x1: or * 0.35, y1: -or * 0.4, x2: or * 0.35, y2: or * 0.4, stroke: line, 'stroke-width': 1.25 }, g);
                break;

            case 'light':
                var lr = Math.min(w, h) / 2;
                el('circle', { cx: 0, cy: 0, r: lr, fill: fillOr('#fef9c3'), stroke: line, 'stroke-width': 1.25 }, g);
                el('line', { x1: -lr * 0.7, y1: -lr * 0.7, x2: lr * 0.7, y2: lr * 0.7, stroke: line, 'stroke-width': 1 }, g);
                el('line', { x1: lr * 0.7, y1: -lr * 0.7, x2: -lr * 0.7, y2: lr * 0.7, stroke: line, 'stroke-width': 1 }, g);
                break;

            case 'text':
                if (ctx.icon) {
                    el('text', { x: 0, y: 0, 'font-size': h * 0.9, 'font-weight': 700, 'text-anchor': 'middle', 'dominant-baseline': 'central', fill: COLORS.text }, g).textContent = 'Aa';
                } else {
                    labelBlock(g, [{ text: s.label || 'Label', size: Math.max(6, h * 0.65), bold: true, fill: s.fill || COLORS.text }], 0, 0, 0);
                }
                break;

            case 'circle':
                el('ellipse', { cx: 0, cy: 0, rx: w / 2, ry: h / 2, fill: fillOr('#e2e8f0'), stroke: line, 'stroke-width': 1.25 }, g);
                if (showText) labelBlock(g, [{ text: s.label, size: fs }], 0, 0, r);
                break;

            default: // rect
                el('rect', { x: x0, y: y0, width: w, height: h, fill: fillOr('#e2e8f0'), stroke: line, 'stroke-width': 1.25 }, g);
                if (showText) labelBlock(g, [{ text: s.label, size: fs }], 0, 0, r);
                break;
        }

        if (!ctx.icon) {
            var tip = el('title', null, g);
            tip.textContent = title || s.label || (LIBRARY[s.type] ? LIBRARY[s.type].name : s.type);
        }
        return g;
    }

    function bedText(info, ctx) {
        if (!info) return '';
        var text = info.label + ' - ' + (info.isMine ? 'Your bed' : info.status);
        if (ctx.showOccupants && info.occupant) text += ' (' + info.occupant + ')';
        return text;
    }

    function drawBed(g, s, ctx, x0, y0, w, h, r) {
        var info = ctx.beds && s.bedId ? ctx.beds[s.bedId] : null;
        var style = bedStyle(info);
        var line = COLORS.line;
        var fs = Math.max(7, Math.min(15, Math.min(w, h) * 0.15));

        el('rect', { x: x0, y: y0, width: w, height: h, rx: 4, fill: style ? style.fill : (s.fill || COLORS.white), stroke: style ? style.stroke : line, 'stroke-width': style ? 2 : 1.25 }, g);
        el('rect', { x: x0 + w * 0.12, y: y0 + h * 0.04, width: w * 0.76, height: Math.min(h * 0.14, 28), rx: 5, fill: COLORS.white, stroke: line, 'stroke-width': 1 }, g);
        var fold = y0 + h * 0.3;
        el('line', { x1: x0, y1: fold, x2: x0 + w, y2: fold, stroke: line, 'stroke-width': 1 }, g);
        el('path', { d: 'M ' + (x0 + w * 0.6) + ' ' + fold + ' L ' + (x0 + w) + ' ' + (fold + h * 0.14), fill: 'none', stroke: line, 'stroke-width': 0.75 }, g);

        if (!ctx.icon) {
            var lines = [{ text: info ? info.label : (s.label || 'Bed'), size: fs, bold: true }];
            if (info) lines.push({ text: info.isMine ? 'Your bed' : info.status, size: fs * 0.8, fill: style ? style.stroke : null });
            if (info && ctx.showOccupants && info.occupant) lines.push({ text: info.occupant, size: fs * 0.75 });
            labelBlock(g, lines, 0, y0 + h * 0.62, r);
        }
        return info ? bedText(info, ctx) : (s.label || 'Single bed (not linked to a bed record)');
    }

    function drawBunk(g, s, ctx, x0, y0, w, h, r) {
        var lower = ctx.beds && s.bedId ? ctx.beds[s.bedId] : null;
        var upper = ctx.beds && s.bedId2 ? ctx.beds[s.bedId2] : null;
        var lowerStyle = bedStyle(lower), upperStyle = bedStyle(upper);
        var line = COLORS.line;
        var fs = Math.max(7, Math.min(13, Math.min(w, h) * 0.14));

        el('rect', { x: x0, y: y0, width: w / 2, height: h, fill: lowerStyle ? lowerStyle.fill : (s.fill || COLORS.white) }, g);
        el('rect', { x: 0, y: y0, width: w / 2, height: h, fill: upperStyle ? upperStyle.fill : (s.fill || COLORS.white) }, g);
        el('rect', { x: x0, y: y0, width: w, height: h, rx: 3, fill: 'none', stroke: line, 'stroke-width': 2 }, g);
        // the "X" is the usual plan symbol for a double-deck bed
        el('line', { x1: x0, y1: y0, x2: x0 + w, y2: y0 + h, stroke: '#94a3b8', 'stroke-width': 0.75 }, g);
        el('line', { x1: x0 + w, y1: y0, x2: x0, y2: y0 + h, stroke: '#94a3b8', 'stroke-width': 0.75 }, g);
        el('rect', { x: x0 + w * 0.1, y: y0 + h * 0.04, width: w * 0.8, height: Math.min(h * 0.12, 24), rx: 5, fill: COLORS.white, stroke: line, 'stroke-width': 1 }, g);
        el('line', { x1: 0, y1: y0 + h * 0.18, x2: 0, y2: y0 + h, stroke: line, 'stroke-width': 0.75, 'stroke-dasharray': '3 3' }, g);

        if (!ctx.icon) {
            var lines = [];
            lines.push({ text: (lower ? lower.label : 'Lower') + ' (L)', size: fs, bold: true, fill: lowerStyle ? lowerStyle.stroke : null });
            lines.push({ text: (upper ? upper.label : 'Upper') + ' (U)', size: fs, bold: true, fill: upperStyle ? upperStyle.stroke : null });
            if (lower && lower.isMine) lines.push({ text: 'Your bed: lower', size: fs * 0.8 });
            if (upper && upper.isMine) lines.push({ text: 'Your bed: upper', size: fs * 0.8 });
            labelBlock(g, lines, 0, y0 + h * 0.6, r);
        }

        var tips = [];
        if (lower) tips.push('Lower: ' + bedText(lower, ctx));
        if (upper) tips.push('Upper: ' + bedText(upper, ctx));
        return tips.length ? 'Double-deck bed\n' + tips.join('\n') : 'Double-deck bed (not linked to bed records)';
    }

    // Dimension labels around the room
    function drawDimensions(svg, width, length) {
        var size = Math.max(10, Math.max(width, length) * 0.028);
        var top = el('text', { x: width / 2, y: -size * 1.2, 'font-size': size, 'text-anchor': 'middle', fill: '#64748b', class: 'rp-dim' }, svg);
        top.textContent = (width / 100).toFixed(2) + ' m';
        var left = el('text', { x: -size * 1.2, y: length / 2, 'font-size': size, 'text-anchor': 'middle', fill: '#64748b', class: 'rp-dim', transform: 'rotate(-90 ' + (-size * 1.2) + ' ' + (length / 2) + ')' }, svg);
        left.textContent = (length / 100).toFixed(2) + ' m';
        el('line', { x1: 0, y1: -size * 0.5, x2: width, y2: -size * 0.5, stroke: '#cbd5e1', 'stroke-width': 1 }, svg);
        el('line', { x1: -size * 0.5, y1: 0, x2: -size * 0.5, y2: length, stroke: '#cbd5e1', 'stroke-width': 1 }, svg);
    }

    // ---------------------------------------------------------------- read-only viewer
    function render(container, plan, beds, options) {
        options = options || {};
        container.innerHTML = '';

        var width = plan.width || 400, length = plan.length || 500;
        var margin = Math.max(width, length) * 0.07;
        var svg = el('svg', {
            viewBox: (-margin) + ' ' + (-margin) + ' ' + (width + margin * 2) + ' ' + (length + margin * 2),
            class: 'rp-svg rp-view',
            role: 'img',
            'aria-label': options.title || 'Room plan'
        }, container);

        el('rect', { x: 0, y: 0, width: width, height: length, fill: COLORS.floor, stroke: '#cbd5e1', 'stroke-width': 1 }, svg);
        drawDimensions(svg, width, length);

        var ctx = { beds: beds || {}, showOccupants: !!options.showOccupants };
        var layer = el('g', null, svg);
        (plan.shapes || []).map(normalize).forEach(function (s) { drawShape(layer, s, ctx); });

        if (options.legend !== false) {
            var legend = document.createElement('div');
            legend.className = 'rp-legend';
            var items = [['Available', 'Available'], ['Reserved', 'Reserved'], ['Occupied', 'Occupied']];
            if (Object.keys(ctx.beds).some(function (k) { return ctx.beds[k].isMine; })) items.unshift(['Mine', 'Your bed']);
            items.forEach(function (item) {
                var c = COLORS.status[item[0]];
                var span = document.createElement('span');
                span.innerHTML = '<i style="background:' + c.fill + ';border-color:' + c.stroke + '"></i>';
                span.appendChild(document.createTextNode(item[1]));
                legend.appendChild(span);
            });
            container.appendChild(legend);
        }
        return svg;
    }

    // Draws every <div class="roomplan-view" data-shapes="..." data-width="..." data-length="..." data-beds="...">
    function renderAll() {
        var nodes = document.querySelectorAll('.roomplan-view[data-shapes]');
        Array.prototype.forEach.call(nodes, function (node) {
            try {
                var plan = {
                    width: Number(node.getAttribute('data-width')),
                    length: Number(node.getAttribute('data-length')),
                    shapes: JSON.parse(node.getAttribute('data-shapes') || '[]')
                };
                var beds = JSON.parse(node.getAttribute('data-beds') || '{}');
                render(node, plan, beds, {
                    showOccupants: node.getAttribute('data-show-occupants') === 'true',
                    legend: node.getAttribute('data-legend') !== 'false',
                    title: node.getAttribute('data-title')
                });
            } catch (err) {
                node.textContent = 'The room plan could not be displayed.';
            }
        });
    }

    // ---------------------------------------------------------------- designer
    function designer(options) {
        var root = options.root;
        var bedsList = options.beds || [];
        var bedsById = {};
        bedsList.forEach(function (b) { bedsById[b.id] = b; });

        var width = options.plan.width || 400;
        var length = options.plan.length || 500;
        var shapes = (options.plan.shapes || []).map(normalize);
        var selectedId = null;
        var zoom = 1, baseScale = 1;
        var showGrid = true, snapOn = true;
        var SNAP = 5;           // cm
        var MARGIN = 60;        // cm around the room
        var history = [], historyIndex = -1;
        var dirty = false;
        var drag = null;

        var toolbar = root.querySelector('.rp-toolbar');
        var palette = root.querySelector('.rp-palette');
        var wrap = root.querySelector('.rp-canvas-wrap');
        var props = root.querySelector('.rp-props');
        var bedsBox = root.querySelector('.rp-beds');
        var statusBar = root.querySelector('.rp-statusbar');
        var svg = el('svg', { class: 'rp-svg rp-edit' }, wrap);

        // ---------- state helpers
        function snapshot() {
            return JSON.stringify({ width: width, length: length, shapes: shapes });
        }

        function restore(json) {
            var data = JSON.parse(json);
            width = data.width;
            length = data.length;
            shapes = data.shapes.map(normalize);
            if (!getSelected()) selectedId = null;
            renderCanvas();
            buildProps();
            buildBeds();
        }

        function commit() {
            history = history.slice(0, historyIndex + 1);
            history.push(snapshot());
            if (history.length > 150) history.shift();
            historyIndex = history.length - 1;
            dirty = true;
            buildBeds();
            updateStatus();
        }

        function undo() {
            if (historyIndex > 0) {
                historyIndex--;
                restore(history[historyIndex]);
                dirty = true;
                updateStatus();
            }
        }

        function redo() {
            if (historyIndex < history.length - 1) {
                historyIndex++;
                restore(history[historyIndex]);
                dirty = true;
                updateStatus();
            }
        }

        function getSelected() {
            for (var i = 0; i < shapes.length; i++) {
                if (shapes[i].id === selectedId) return shapes[i];
            }
            return null;
        }

        function scale() { return baseScale * zoom; }

        function toSvg(evt) {
            var pt = svg.createSVGPoint();
            pt.x = evt.clientX;
            pt.y = evt.clientY;
            return pt.matrixTransform(svg.getScreenCTM().inverse());
        }

        // Half of the width and height of the (rotated) shape's bounding box
        function halfExtents(s) {
            var rad = s.r * Math.PI / 180;
            var c = Math.abs(Math.cos(rad)), si = Math.abs(Math.sin(rad));
            return { x: (s.w / 2) * c + (s.h / 2) * si, y: (s.w / 2) * si + (s.h / 2) * c };
        }

        function snapPosition(s, noSnap) {
            if (!snapOn || noSnap) {
                s.x = round(s.x, 1);
                s.y = round(s.y, 1);
                return;
            }
            var half = halfExtents(s);
            s.x = round(Math.round((s.x - half.x) / SNAP) * SNAP + half.x, 1);
            s.y = round(Math.round((s.y - half.y) / SNAP) * SNAP + half.y, 1);
        }

        function visibleCenter() {
            var rect = wrap.getBoundingClientRect();
            var p = toSvg({ clientX: rect.left + rect.width / 2, clientY: rect.top + rect.height / 2 });
            return {
                x: Math.min(Math.max(p.x, 0), width),
                y: Math.min(Math.max(p.y, 0), length)
            };
        }

        function addShape(type, x, y, extra) {
            var def = LIBRARY[type];
            var s = normalize({ type: type, x: x, y: y, w: def.w, h: def.h, r: 0, label: type === 'text' ? 'Label' : '' });
            if (extra) Object.keys(extra).forEach(function (k) { s[k] = extra[k]; });
            snapPosition(s);
            shapes.push(s);
            selectedId = s.id;
            renderCanvas();
            buildProps();
            commit();
            return s;
        }

        // Lock saved links, but allow correcting a newly placed bed before saving.
        var lockedBeds = new Set();
        shapes.forEach(function (shape) {
            [shape.bedId, shape.bedId2].forEach(function (id) {
                if (bedsById[id] && bedsById[id].status !== 'Available') lockedBeds.add(id);
            });
        });

        function lockedShape(shape) {
            return lockedBeds.has(shape.bedId) || lockedBeds.has(shape.bedId2);
        }

        function deleteSelected() {
            if (selectedId && lockedShape(getSelected())) {
                window.alert('This shape contains an occupied or reserved bed. You can move it, but cannot remove it.');
                return;
            }
            if (!selectedId) return;
            shapes = shapes.filter(function (s) { return s.id !== selectedId; });
            selectedId = null;
            renderCanvas();
            buildProps();
            commit();
        }

        function duplicateSelected() {
            var s = getSelected();
            if (!s) return;
            var copy = normalize(JSON.parse(JSON.stringify(s)));
            copy.id = newId();
            copy.x += 20;
            copy.y += 20;
            copy.bedId = null;
            copy.bedId2 = null;
            copy.auto = false;
            shapes.push(copy);
            selectedId = copy.id;
            renderCanvas();
            buildProps();
            commit();
        }

        function rotateSelected(delta) {
            var s = getSelected();
            if (!s) return;
            s.r = ((s.r + delta) % 360 + 360) % 360;
            snapPosition(s);
            renderCanvas();
            updatePropValues();
            commit();
        }

        function moveSelectedInList(toFront) {
            var s = getSelected();
            if (!s) return;
            shapes = shapes.filter(function (x) { return x.id !== s.id; });
            if (toFront) shapes.push(s); else shapes.unshift(s);
            renderCanvas();
            commit();
        }

        function nudge(dx, dy) {
            var s = getSelected();
            if (!s) return;
            s.x = round(s.x + dx, 1);
            s.y = round(s.y + dy, 1);
            renderCanvas();
            updatePropValues();
            commit();
        }

        function drawOuterWalls() {
            var hasAuto = shapes.some(function (s) { return s.auto; });
            if (hasAuto && !window.confirm('Replace the outer walls that were drawn before?')) return;
            shapes = shapes.filter(function (s) { return !s.auto; });
            var t = 15;
            var walls = [
                { type: 'wall', x: width / 2, y: t / 2, w: width, h: t },
                { type: 'wall', x: width / 2, y: length - t / 2, w: width, h: t },
                { type: 'wall', x: t / 2, y: length / 2, w: t, h: length - t * 2 },
                { type: 'wall', x: width - t / 2, y: length / 2, w: t, h: length - t * 2 }
            ].map(function (wl) { wl.auto = true; return normalize(wl); });
            shapes = walls.concat(shapes);
            selectedId = null;
            renderCanvas();
            buildProps();
            commit();
        }

        // ---------- canvas
        function fit() {
            var availableW = Math.max(200, wrap.clientWidth - 24);
            var availableH = Math.max(300, wrap.clientHeight - 24);
            baseScale = Math.min(availableW / (width + MARGIN * 2), availableH / (length + MARGIN * 2));
            zoom = 1;
            renderCanvas();
        }

        function setZoom(value) {
            zoom = Math.min(4, Math.max(0.25, value));
            renderCanvas();
        }

        function renderCanvas() {
            while (svg.firstChild) svg.removeChild(svg.firstChild);

            var vbW = width + MARGIN * 2, vbH = length + MARGIN * 2;
            svg.setAttribute('viewBox', (-MARGIN) + ' ' + (-MARGIN) + ' ' + vbW + ' ' + vbH);
            svg.setAttribute('width', Math.round(vbW * scale()));
            svg.setAttribute('height', Math.round(vbH * scale()));

            var defs = el('defs', null, svg);
            var minor = el('pattern', { id: 'rpGridMinor', width: 10, height: 10, patternUnits: 'userSpaceOnUse' }, defs);
            el('path', { d: 'M 10 0 L 0 0 0 10', fill: 'none', stroke: '#eef2f6', 'stroke-width': 1 }, minor);
            var major = el('pattern', { id: 'rpGridMajor', width: 100, height: 100, patternUnits: 'userSpaceOnUse' }, defs);
            el('rect', { width: 100, height: 100, fill: 'url(#rpGridMinor)' }, major);
            el('path', { d: 'M 100 0 L 0 0 0 100', fill: 'none', stroke: '#d5dde7', 'stroke-width': 1 }, major);

            el('rect', { x: 0, y: 0, width: width, height: length, fill: COLORS.floor, stroke: '#94a3b8', 'stroke-width': 1, class: 'rp-floor' }, svg);
            if (showGrid) el('rect', { x: 0, y: 0, width: width, height: length, fill: 'url(#rpGridMajor)', 'pointer-events': 'none' }, svg);
            drawDimensions(svg, width, length);

            var ctx = { beds: bedsById, showOccupants: true };
            var layer = el('g', { class: 'rp-layer' }, svg);
            shapes.forEach(function (s) { drawShape(layer, s, ctx); });

            var s = getSelected();
            if (s) drawSelection(s);
        }

        function drawSelection(s) {
            var px = 1 / scale();           // one screen pixel in cm
            var hs = 9 * px;                // handle size
            var x0 = -s.w / 2, y0 = -s.h / 2;
            var g = el('g', { class: 'rp-selection', transform: 'translate(' + s.x + ' ' + s.y + ') rotate(' + s.r + ')' }, svg);

            el('rect', { x: x0 - 3 * px, y: y0 - 3 * px, width: s.w + 6 * px, height: s.h + 6 * px, fill: 'none', stroke: '#2563eb', 'stroke-width': 1.5, 'stroke-dasharray': '5 3', 'pointer-events': 'none' }, g);

            // rotation handle
            var rotY = y0 - 28 * px;
            el('line', { x1: 0, y1: y0, x2: 0, y2: rotY, stroke: '#2563eb', 'stroke-width': 1.25, 'pointer-events': 'none' }, g);
            el('circle', { cx: 0, cy: rotY, r: hs * 0.65, fill: '#ffffff', stroke: '#2563eb', 'stroke-width': 1.5, 'data-handle': 'rot', class: 'rp-handle rp-handle-rot' }, g);

            var handles = [
                ['nw', -1, -1], ['n', 0, -1], ['ne', 1, -1], ['e', 1, 0],
                ['se', 1, 1], ['s', 0, 1], ['sw', -1, 1], ['w', -1, 0]
            ];
            handles.forEach(function (hd) {
                el('rect', {
                    x: hd[1] * s.w / 2 - hs / 2,
                    y: hd[2] * s.h / 2 - hs / 2,
                    width: hs, height: hs,
                    fill: '#ffffff', stroke: '#2563eb', 'stroke-width': 1.5,
                    'data-handle': hd[0], class: 'rp-handle rp-handle-' + hd[0]
                }, g);
            });

            var half = halfExtents(s);
            var info = el('text', {
                x: s.x, y: s.y + half.y + 16 * px,
                'font-size': 11 * px, 'text-anchor': 'middle', fill: '#2563eb', class: 'rp-size-label', 'pointer-events': 'none'
            }, svg);
            info.textContent = round(s.w, 1) + ' × ' + round(s.h, 1) + ' cm' + (s.r ? '  ·  ' + s.r + '°' : '');
        }

        // ---------- pointer interaction
        svg.addEventListener('pointerdown', function (e) {
            if (e.button !== 0) return;
            var p = toSvg(e);
            var handle = e.target.closest('[data-handle]');
            var selected = getSelected();

            if (handle && selected) {
                drag = { mode: handle.getAttribute('data-handle') === 'rot' ? 'rotate' : 'resize', handle: handle.getAttribute('data-handle'), start: JSON.parse(JSON.stringify(selected)), p0: p, moved: false };
            } else {
                var shapeEl = e.target.closest('.rp-shape');
                if (shapeEl) {
                    selectedId = shapeEl.getAttribute('data-id');
                    var s = getSelected();
                    drag = { mode: 'move', start: JSON.parse(JSON.stringify(s)), p0: p, moved: false };
                    renderCanvas();
                    buildProps();
                } else {
                    if (selectedId) {
                        selectedId = null;
                        renderCanvas();
                        buildProps();
                    }
                    return;
                }
            }
            svg.setPointerCapture(e.pointerId);
            e.preventDefault();
        });

        svg.addEventListener('pointermove', function (e) {
            if (!drag) return;
            var s = getSelected();
            if (!s) return;
            var p = toSvg(e);
            var start = drag.start;

            if (drag.mode === 'move') {
                s.x = start.x + (p.x - drag.p0.x);
                s.y = start.y + (p.y - drag.p0.y);
                snapPosition(s, e.altKey);
            } else if (drag.mode === 'rotate') {
                var angle = Math.atan2(p.y - start.y, p.x - start.x) * 180 / Math.PI + 90;
                var step = (snapOn && !e.altKey) ? 15 : 1;
                s.r = ((Math.round(angle / step) * step) % 360 + 360) % 360;
            } else {
                resize(s, start, p, drag.handle, e.altKey);
            }

            drag.moved = true;
            renderCanvas();
            updatePropValues();
        });

        function endDrag() {
            if (drag && drag.moved) commit();
            drag = null;
        }
        svg.addEventListener('pointerup', endDrag);
        svg.addEventListener('pointercancel', endDrag);

        function resize(s, start, p, handle, noSnap) {
            var rad = start.r * Math.PI / 180;
            var cos = Math.cos(rad), sin = Math.sin(rad);
            // pointer position in the shape's own (unrotated) coordinates
            var dx = p.x - start.x, dy = p.y - start.y;
            var lx = dx * cos + dy * sin;
            var ly = -dx * sin + dy * cos;

            var left = -start.w / 2, right = start.w / 2, top = -start.h / 2, bottom = start.h / 2;
            var sx = handle.indexOf('e') >= 0 ? 1 : (handle.indexOf('w') >= 0 ? -1 : 0);
            var sy = handle.indexOf('s') >= 0 ? 1 : (handle.indexOf('n') >= 0 ? -1 : 0);
            var MIN = 5;

            if (sx === 1) right = lx;
            if (sx === -1) left = lx;
            if (sy === 1) bottom = ly;
            if (sy === -1) top = ly;

            var w = right - left, h = bottom - top;
            if (snapOn && !noSnap) {
                w = Math.round(w / SNAP) * SNAP;
                h = Math.round(h / SNAP) * SNAP;
            }
            w = Math.max(MIN, w);
            h = Math.max(MIN, h);
            if (sx === 1) right = left + w;
            if (sx === -1) left = right - w;
            if (sy === 1) bottom = top + h;
            if (sy === -1) top = bottom - h;

            var cx = (left + right) / 2, cy = (top + bottom) / 2;
            s.w = round(right - left, 1);
            s.h = round(bottom - top, 1);
            s.x = round(start.x + cx * cos - cy * sin, 1);
            s.y = round(start.y + cx * sin + cy * cos, 1);
        }

        // clicking the grey area around the room also clears the selection
        wrap.addEventListener('pointerdown', function (e) {
            if (e.target === wrap && selectedId) {
                selectedId = null;
                renderCanvas();
                buildProps();
            }
        });

        // zoom with Ctrl + mouse wheel
        wrap.addEventListener('wheel', function (e) {
            if (!e.ctrlKey) return;
            e.preventDefault();
            setZoom(zoom * (e.deltaY < 0 ? 1.15 : 1 / 1.15));
            updateStatus();
        }, { passive: false });

        // drag a shape from the palette onto the room
        wrap.addEventListener('dragover', function (e) { e.preventDefault(); e.dataTransfer.dropEffect = 'copy'; });
        wrap.addEventListener('drop', function (e) {
            e.preventDefault();
            var type = e.dataTransfer.getData('text/plain');
            if (!LIBRARY[type]) return;
            var p = toSvg(e);
            addShape(type, p.x, p.y);
        });

        // keyboard shortcuts
        document.addEventListener('keydown', function (e) {
            var tag = (e.target.tagName || '').toLowerCase();
            if (tag === 'input' || tag === 'textarea' || tag === 'select') return;

            var key = e.key.toLowerCase();
            if ((e.ctrlKey || e.metaKey) && key === 'z' && !e.shiftKey) { e.preventDefault(); undo(); return; }
            if ((e.ctrlKey || e.metaKey) && (key === 'y' || (key === 'z' && e.shiftKey))) { e.preventDefault(); redo(); return; }
            if ((e.ctrlKey || e.metaKey) && key === 'd') { e.preventDefault(); duplicateSelected(); return; }
            if (!selectedId) return;

            var step = e.shiftKey ? 10 : 1;
            if (key === 'delete' || key === 'backspace') { e.preventDefault(); deleteSelected(); }
            else if (key === 'arrowleft') { e.preventDefault(); nudge(-step, 0); }
            else if (key === 'arrowright') { e.preventDefault(); nudge(step, 0); }
            else if (key === 'arrowup') { e.preventDefault(); nudge(0, -step); }
            else if (key === 'arrowdown') { e.preventDefault(); nudge(0, step); }
            else if (key === 'r') { e.preventDefault(); rotateSelected(e.shiftKey ? -90 : 90); }
            else if (key === 'escape') { selectedId = null; renderCanvas(); buildProps(); }
        });

        // ---------- palette
        function iconSvg(type) {
            var def = LIBRARY[type];
            var pad = Math.max(def.w, def.h) * 0.08;
            var icon = el('svg', { viewBox: (-def.w / 2 - pad) + ' ' + (-def.h / 2 - pad) + ' ' + (def.w + pad * 2) + ' ' + (def.h + pad * 2), class: 'rp-icon', 'aria-hidden': 'true' });
            drawShape(icon, normalize({ type: type, x: 0, y: 0, w: def.w, h: def.h, r: 0 }), { icon: true, beds: {} });
            return icon;
        }

        function buildPalette() {
            palette.innerHTML = '';
            GROUPS.forEach(function (group) {
                var heading = document.createElement('div');
                heading.className = 'rp-group';
                heading.textContent = group;
                palette.appendChild(heading);

                var grid = document.createElement('div');
                grid.className = 'rp-palette-grid';
                Object.keys(LIBRARY).filter(function (t) { return LIBRARY[t].group === group; }).forEach(function (type) {
                    var btn = document.createElement('button');
                    btn.type = 'button';
                    btn.className = 'rp-tool';
                    btn.draggable = true;
                    btn.title = 'Click to add, or drag onto the room: ' + LIBRARY[type].name;
                    btn.appendChild(iconSvg(type));
                    var name = document.createElement('span');
                    name.textContent = LIBRARY[type].name;
                    btn.appendChild(name);
                    btn.addEventListener('click', function () {
                        var c = visibleCenter();
                        addShape(type, c.x, c.y);
                    });
                    btn.addEventListener('dragstart', function (e) {
                        e.dataTransfer.setData('text/plain', type);
                        e.dataTransfer.effectAllowed = 'copy';
                    });
                    grid.appendChild(btn);
                });
                palette.appendChild(grid);
            });
        }

        // ---------- toolbar
        function buildToolbar() {
            toolbar.innerHTML =
                '<div class="btn-group btn-group-sm" role="group">' +
                '  <button type="button" class="btn btn-outline-secondary" data-act="undo" title="Undo (Ctrl+Z)">&#8630; Undo</button>' +
                '  <button type="button" class="btn btn-outline-secondary" data-act="redo" title="Redo (Ctrl+Y)">&#8631; Redo</button>' +
                '</div>' +
                '<div class="btn-group btn-group-sm" role="group">' +
                '  <button type="button" class="btn btn-outline-secondary" data-act="zoom-out" title="Zoom out">&minus;</button>' +
                '  <button type="button" class="btn btn-outline-secondary rp-zoom-label" data-act="fit" title="Fit to screen">100%</button>' +
                '  <button type="button" class="btn btn-outline-secondary" data-act="zoom-in" title="Zoom in">+</button>' +
                '</div>' +
                '<div class="form-check form-switch form-check-inline mb-0">' +
                '  <input class="form-check-input" type="checkbox" id="rpGrid" checked><label class="form-check-label small" for="rpGrid">Grid</label>' +
                '</div>' +
                '<div class="form-check form-switch form-check-inline mb-0">' +
                '  <input class="form-check-input" type="checkbox" id="rpSnap" checked><label class="form-check-label small" for="rpSnap">Snap ' + SNAP + ' cm</label>' +
                '</div>' +
                '<button type="button" class="btn btn-sm btn-outline-danger ms-auto" data-act="clear">Clear all</button>';

            toolbar.addEventListener('click', function (e) {
                var btn = e.target.closest('[data-act]');
                if (!btn) return;
                var act = btn.getAttribute('data-act');
                if (act === 'undo') undo();
                if (act === 'redo') redo();
                if (act === 'zoom-in') setZoom(zoom * 1.25);
                if (act === 'zoom-out') setZoom(zoom / 1.25);
                if (act === 'fit') fit();
                if (act === 'clear' && lockedBeds.size) {
                    window.alert('Cannot clear a plan with occupied or reserved beds.');
                    return;
                }
                if (act === 'clear' && shapes.length > 0 && window.confirm('Remove every shape from this room plan?')) {
                    shapes = [];
                    selectedId = null;
                    renderCanvas();
                    buildProps();
                    commit();
                }
                updateStatus();
            });

            toolbar.querySelector('#rpGrid').addEventListener('change', function () { showGrid = this.checked; renderCanvas(); });
            toolbar.querySelector('#rpSnap').addEventListener('change', function () { snapOn = this.checked; updateStatus(); });
        }

        // ---------- properties panel
        function bedOptions(selected) {
            var html = '<option value="">- not linked -</option>';
            bedsList.forEach(function (b) {
                html += '<option value="' + b.id + '"' + (Number(selected) === b.id ? ' selected' : '') + '>' +
                    escapeHtml(b.label + ' (' + b.status + ')') + '</option>';
            });
            return html;
        }

        function buildProps() {
            var s = getSelected();

            if (!s) {
                props.innerHTML =
                    '<h6 class="rp-props-title">Room size</h6>' +
                    '<div class="row g-2 mb-2">' +
                    '  <div class="col-6"><label class="form-label small mb-0">Width (cm)</label><input type="number" class="form-control form-control-sm" min="100" max="3000" step="10" id="rpRoomW" value="' + width + '"></div>' +
                    '  <div class="col-6"><label class="form-label small mb-0">Length (cm)</label><input type="number" class="form-control form-control-sm" min="100" max="3000" step="10" id="rpRoomL" value="' + length + '"></div>' +
                    '</div>' +
                    '<button type="button" class="btn btn-sm btn-outline-primary w-100 mb-3" id="rpWalls">Draw outer walls</button>' +
                    '<div class="rp-help small text-muted">' +
                    '  <p class="mb-1"><strong>How to draw</strong></p>' +
                    '  <ul class="ps-3 mb-0">' +
                    '    <li>Click a shape on the left, or drag it onto the room.</li>' +
                    '    <li>Drag a shape to move it. Use the square handles to resize and the round handle to rotate.</li>' +
                    '    <li>Link each bed shape to a bed record so its status shows on the plan.</li>' +
                    '    <li>Keys: <kbd>Del</kbd> delete, <kbd>R</kbd> rotate, arrows move, <kbd>Ctrl+D</kbd> duplicate, <kbd>Ctrl+Z</kbd> undo. Hold <kbd>Alt</kbd> to move freely.</li>' +
                    '  </ul>' +
                    '</div>';

                var roomW = props.querySelector('#rpRoomW'), roomL = props.querySelector('#rpRoomL');
                var applySize = function () {
                    var w = Number(roomW.value), l = Number(roomL.value);
                    if (w >= 100 && w <= 3000 && l >= 100 && l <= 3000) {
                        width = w;
                        length = l;
                        renderCanvas();
                    }
                };
                roomW.addEventListener('input', applySize);
                roomL.addEventListener('input', applySize);
                roomW.addEventListener('change', function () { applySize(); commit(); });
                roomL.addEventListener('change', function () { applySize(); commit(); });
                props.querySelector('#rpWalls').addEventListener('click', drawOuterWalls);
                return;
            }

            var def = LIBRARY[s.type];
            var html = '<h6 class="rp-props-title"><span class="rp-props-icon"></span>' + escapeHtml(def.name) + '</h6>';

            if (s.type === 'bed') {
                html += field('Linked bed record', '<select class="form-select form-select-sm" data-prop="bedId">' + bedOptions(s.bedId) + '</select>');
            }
            if (s.type === 'bunk') {
                html += field('Lower bed', '<select class="form-select form-select-sm" data-prop="bedId">' + bedOptions(s.bedId) + '</select>');
                html += field('Upper bed', '<select class="form-select form-select-sm" data-prop="bedId2">' + bedOptions(s.bedId2) + '</select>');
            }

            html += field(s.type === 'text' ? 'Text' : 'Label', '<input type="text" class="form-control form-control-sm" maxlength="40" data-prop="label" value="' + escapeHtml(s.label) + '">');
            html +=
                '<div class="row g-2 mb-2">' +
                '  <div class="col-6"><label class="form-label small mb-0">Width (cm)</label><input type="number" class="form-control form-control-sm" min="5" step="5" data-prop="w"></div>' +
                '  <div class="col-6"><label class="form-label small mb-0">Length (cm)</label><input type="number" class="form-control form-control-sm" min="5" step="5" data-prop="h"></div>' +
                '  <div class="col-6"><label class="form-label small mb-0">Center X</label><input type="number" class="form-control form-control-sm" step="5" data-prop="x"></div>' +
                '  <div class="col-6"><label class="form-label small mb-0">Center Y</label><input type="number" class="form-control form-control-sm" step="5" data-prop="y"></div>' +
                '</div>' +
                '<label class="form-label small mb-0">Rotation (degrees)</label>' +
                '<div class="input-group input-group-sm mb-2">' +
                '  <button type="button" class="btn btn-outline-secondary" data-do="rotl" title="Rotate left">&#10226; 90°</button>' +
                '  <input type="number" class="form-control" step="15" data-prop="r">' +
                '  <button type="button" class="btn btn-outline-secondary" data-do="rotr" title="Rotate right (R)">90° &#10227;</button>' +
                '</div>' +
                '<label class="form-label small mb-0">Color</label>' +
                '<div class="input-group input-group-sm mb-3">' +
                '  <input type="color" class="form-control form-control-color" data-prop="fill" value="' + (s.fill || '#ffffff') + '">' +
                '  <button type="button" class="btn btn-outline-secondary" data-do="resetfill">Default</button>' +
                '</div>' +
                '<div class="d-grid gap-1">' +
                '  <div class="btn-group btn-group-sm">' +
                '    <button type="button" class="btn btn-outline-secondary" data-do="dup">Duplicate</button>' +
                '    <button type="button" class="btn btn-outline-secondary" data-do="front">To front</button>' +
                '    <button type="button" class="btn btn-outline-secondary" data-do="back">To back</button>' +
                '  </div>' +
                '  <button type="button" class="btn btn-sm btn-outline-danger" data-do="delete">Delete shape</button>' +
                '</div>';

            props.innerHTML = html;
            if (lockedShape(s)) {
                props.querySelector('[data-do="delete"]').disabled = true;
                ['bedId', 'bedId2'].forEach(function (key) {
                    if (lockedBeds.has(s[key])) props.querySelector('[data-prop="' + key + '"]').disabled = true;
                });
                props.insertAdjacentHTML('beforeend', '<p class="small mt-2">Occupied and reserved beds must stay linked. Drag the shape to reposition it.</p>');
            }
            props.querySelector('.rp-props-icon').appendChild(iconSvg(s.type));
            updatePropValues();

            Array.prototype.forEach.call(props.querySelectorAll('[data-prop]'), function (input) {
                var prop = input.getAttribute('data-prop');
                input.addEventListener('input', function () {
                    applyProp(prop, input.value);
                    renderCanvas();
                });
                input.addEventListener('change', function () {
                    applyProp(prop, input.value);
                    renderCanvas();
                    commit();
                });
            });

            Array.prototype.forEach.call(props.querySelectorAll('[data-do]'), function (btn) {
                btn.addEventListener('click', function () {
                    var act = btn.getAttribute('data-do');
                    if (act === 'rotl') rotateSelected(-90);
                    if (act === 'rotr') rotateSelected(90);
                    if (act === 'dup') duplicateSelected();
                    if (act === 'front') moveSelectedInList(true);
                    if (act === 'back') moveSelectedInList(false);
                    if (act === 'delete') deleteSelected();
                    if (act === 'resetfill') {
                        var cur = getSelected();
                        if (cur) { cur.fill = ''; renderCanvas(); commit(); }
                    }
                });
            });
        }

        function field(label, control) {
            return '<div class="mb-2"><label class="form-label small mb-0">' + escapeHtml(label) + '</label>' + control + '</div>';
        }

        function applyProp(prop, value) {
            var s = getSelected();
            if (!s) return;
            if (prop === 'label') s.label = value;
            else if (prop === 'fill') s.fill = value;
            else if (prop === 'bedId' || prop === 'bedId2') s[prop] = value ? Number(value) : null;
            else {
                var n = Number(value);
                if (isNaN(n)) return;
                if (prop === 'w' || prop === 'h') n = Math.max(5, n);
                if (prop === 'r') n = ((n % 360) + 360) % 360;
                s[prop] = n;
            }
        }

        // updates the number boxes while dragging, without rebuilding the panel
        function updatePropValues() {
            var s = getSelected();
            if (!s) return;
            ['w', 'h', 'x', 'y', 'r'].forEach(function (prop) {
                var input = props.querySelector('[data-prop="' + prop + '"]');
                if (input && document.activeElement !== input) input.value = round(s[prop], 1);
            });
        }

        // ---------- beds checklist
        function buildBeds() {
            if (!bedsBox) return;
            if (bedsList.length === 0) {
                bedsBox.innerHTML = '<p class="small text-muted mb-0">This room has no bed records yet. Add beds first so you can link them to the drawing.</p>';
                return;
            }

            var counts = {};
            shapes.forEach(function (s) {
                if (s.bedId) counts[s.bedId] = (counts[s.bedId] || 0) + 1;
                if (s.bedId2) counts[s.bedId2] = (counts[s.bedId2] || 0) + 1;
            });

            var html = '<h6 class="rp-props-title">Beds in this room</h6><ul class="list-unstyled small mb-0">';
            bedsList.forEach(function (b) {
                var count = counts[b.id] || 0;
                var c = COLORS.status[b.status] || COLORS.status.Available;
                html += '<li class="d-flex align-items-center gap-2 mb-1">' +
                    '<i class="rp-dot" style="background:' + c.fill + ';border-color:' + c.stroke + '"></i>' +
                    '<span class="flex-grow-1">' + escapeHtml(b.label) + ' <span class="text-muted">' + escapeHtml(b.type) + '</span></span>';
                if (count === 0) html += '<button type="button" class="btn btn-sm btn-outline-primary py-0" data-place="' + b.id + '">Place</button>';
                else if (count === 1) html += '<span class="text-success">&#10003; placed</span>';
                else html += '<span class="text-danger" title="Link each bed only once">placed ' + count + '&times;</span>';
                html += '</li>';
            });
            html += '</ul>';
            bedsBox.innerHTML = html;

            Array.prototype.forEach.call(bedsBox.querySelectorAll('[data-place]'), function (btn) {
                btn.addEventListener('click', function () {
                    var bed = bedsById[Number(btn.getAttribute('data-place'))];
                    var c = visibleCenter();
                    if (bed.type.indexOf('Double Deck') >= 0) {
                        var extra = bed.type.indexOf('Upper') >= 0 ? { bedId2: bed.id } : { bedId: bed.id };
                        addShape('bunk', c.x, c.y, extra);
                    } else {
                        addShape('bed', c.x, c.y, { bedId: bed.id });
                    }
                });
            });
        }

        function updateStatus() {
            var label = toolbar.querySelector('.rp-zoom-label');
            if (label) label.textContent = Math.round(zoom * 100) + '%';
            if (statusBar) {
                statusBar.textContent = shapes.length + ' shape' + (shapes.length === 1 ? '' : 's') +
                    '  ·  Room ' + (width / 100).toFixed(2) + ' m × ' + (length / 100).toFixed(2) + ' m' +
                    '  ·  Grid: small square 10 cm, big square 1 m' +
                    '  ·  Snap ' + (snapOn ? 'on' : 'off') +
                    (dirty ? '  ·  Unsaved changes' : '');
            }
        }

        function escapeHtml(text) {
            return String(text == null ? '' : text)
                .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
                .replace(/"/g, '&quot;').replace(/'/g, '&#39;');
        }

        // ---------- saving
        if (options.form) {
            options.form.addEventListener('submit', function (event) {
                var missing = bedsList.filter(function (bed) {
                    return bed.status !== 'Available' && !shapes.some(function (shape) {
                        return shape.bedId === bed.id || shape.bedId2 === bed.id;
                    });
                });
                if (missing.length) {
                    event.preventDefault();
                    window.alert('Place and link these occupied or reserved beds before saving: ' +
                        missing.map(function (bed) { return bed.label; }).join(', '));
                    return;
                }
                options.inputs.shapes.value = JSON.stringify(shapes);
                options.inputs.width.value = Math.round(width);
                options.inputs.length.value = Math.round(length);
                dirty = false;
            });
        }

        window.addEventListener('beforeunload', function (e) {
            if (dirty) {
                e.preventDefault();
                e.returnValue = '';
            }
        });

        // ---------- start
        buildToolbar();
        buildPalette();
        if (options.isNew && shapes.length === 0) {
            var t = 15;
            shapes = [
                { type: 'wall', x: width / 2, y: t / 2, w: width, h: t, auto: true },
                { type: 'wall', x: width / 2, y: length - t / 2, w: width, h: t, auto: true },
                { type: 'wall', x: t / 2, y: length / 2, w: t, h: length - t * 2, auto: true },
                { type: 'wall', x: width - t / 2, y: length / 2, w: t, h: length - t * 2, auto: true }
            ].map(normalize);
        }
        history = [snapshot()];
        historyIndex = 0;
        fit();
        buildProps();
        buildBeds();
        updateStatus();
        window.addEventListener('resize', function () { if (zoom === 1) fit(); });

        return {
            getShapes: function () { return shapes; },
            addShape: addShape,
            select: function (id) { selectedId = id; renderCanvas(); buildProps(); }
        };
    }

    window.RoomPlan = {
        library: LIBRARY,
        render: render,
        renderAll: renderAll,
        designer: designer
    };

    document.addEventListener('DOMContentLoaded', renderAll);
})(window, document);
