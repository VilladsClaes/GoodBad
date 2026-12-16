// Kvadrantkort inspireret af ProductChart: kvalitet (op/ned) mod popularitet
// eller pris (venstre/højre). Tegnes som ren SVG uden eksterne biblioteker.
(function () {
    'use strict';

    var holder = document.getElementById('quadrant-chart');
    var dataEl = document.getElementById('quadrant-data');
    if (!holder || !dataEl) return;

    var points = [];
    try { points = JSON.parse(dataEl.textContent || '[]'); } catch (e) { points = []; }

    var xSelect = document.getElementById('quad-x');
    var ySelect = document.getElementById('quad-y');
    var empty = document.getElementById('quadrant-empty');
    var ns = 'http://www.w3.org/2000/svg';

    var axes = {
        sustainability: {
            label: 'Bæredygtighed (holdbarhed og reparerbarhed)',
            short: 'Bæredygtighed',
            low: 'Skrøbelig',
            high: 'Holder længe',
            get: function (p) { return p.sustainabilityScore != null ? p.sustainabilityScore : p.score; },
            fixed: [0, 100],
            format: function (v) { return Math.round(v).toString(); }
        },
        sharing: {
            label: 'Delbarhed (lån først → køb selv)',
            short: 'Delbarhed',
            low: 'Køb selv',
            high: 'Lån den først',
            get: function (p) { return p.shareScore; },
            fixed: [0, 100],
            format: function (v) { return Math.round(v).toString(); }
        },
        quality: {
            label: 'Kvalitet',
            short: 'Kvalitet',
            low: 'Dårlig kvalitet',
            high: 'God kvalitet',
            get: function (p) { return p.score; },
            fixed: [0, 100],
            format: function (v) { return Math.round(v).toString(); }
        },
        popularity: {
            label: 'Popularitet (anmeldelser, stemmer og lister)',
            short: 'Popularitet',
            low: 'Upopulær',
            high: 'Populær',
            get: function (p) { return p.popularity; },
            sqrt: true,
            format: function (v) { return Math.round(v).toString(); }
        },
        price: {
            label: 'Pris (kr.)',
            short: 'Pris',
            low: 'Billig',
            high: 'Dyr',
            get: function (p) { return p.priceDkk == null ? null : Number(p.priceDkk); },
            format: function (v) { return formatKr(Math.round(v)); }
        }
    };

    function sustainabilityOf(p) {
        return p.sustainabilityScore != null ? p.sustainabilityScore : p.score;
    }

    function formatKr(value) {
        try { return value.toLocaleString('da-DK') + ' kr.'; }
        catch (e) { return value + ' kr.'; }
    }

    function median(values) {
        if (!values.length) return 0;
        var sorted = values.slice().sort(function (a, b) { return a - b; });
        var mid = Math.floor(sorted.length / 2);
        return sorted.length % 2 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }

    function scoreColor(score) {
        if (score >= 60) return '#1a8f4c';
        if (score >= 40) return '#d9911a';
        return '#c0392b';
    }

    // Deterministic spread so points with identical values do not sit exactly on top of each other.
    function hash(id) {
        var x = Math.sin(id * 12.9898) * 43758.5453;
        return (x - Math.floor(x)) * 2 - 1;
    }

    function create(tag, attrs) {
        var el = document.createElementNS(ns, tag);
        for (var key in attrs) {
            if (Object.prototype.hasOwnProperty.call(attrs, key)) el.setAttribute(key, attrs[key]);
        }
        return el;
    }

    function escapeHtml(value) {
        return String(value == null ? '' : value).replace(/[&<>"']/g, function (c) {
            return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
        });
    }

    function createTooltip() {
        var tip = document.createElement('div');
        tip.className = 'quadrant-tooltip';
        tip.hidden = true;
        holder.appendChild(tip);
        return tip;
    }

    function draw() {
        var xKey = xSelect ? xSelect.value : 'popularity';
        var yKey = ySelect ? ySelect.value : 'sustainability';
        var xAxis = axes[xKey], yAxis = axes[yKey];

        var title = document.getElementById('quad-title');
        if (title) title.textContent = yAxis.short + ' mod ' + xAxis.short.toLowerCase();

        holder.querySelectorAll('svg, .quadrant-tooltip').forEach(function (el) { el.remove(); });
        var tooltip = createTooltip();

        var visible = points.filter(function (p) {
            var xv = xAxis.get(p), yv = yAxis.get(p);
            return xv != null && yv != null && isFinite(xv) && isFinite(yv);
        });

        if (!visible.length) {
            if (empty) {
                empty.hidden = false;
                var wantsPrice = xKey === 'price' || yKey === 'price';
                var anyPrice = points.some(function (p) { return p.priceDkk != null; });
                empty.textContent = wantsPrice && !anyPrice
                    ? 'Ingen af de anmeldte produkter har en registreret pris endnu. Skift akse til popularitet, eller se listen.'
                    : 'Ingen produkter med anmeldelser i dette udsnit endnu.';
            }
            holder.hidden = true;
            return;
        }
        holder.hidden = false;
        if (empty) empty.hidden = true;

        var W = 780, H = 540, left = 62, right = 24, top = 28, bottom = 62;
        var plotW = W - left - right;
        var plotH = H - top - bottom;

        var xs = visible.map(function (p) { return xAxis.get(p); });
        var ys = visible.map(function (p) { return yAxis.get(p); });

        var xMin = 0, xMax = Math.max.apply(null, xs);
        if (xAxis.fixed) { xMin = xAxis.fixed[0]; xMax = xAxis.fixed[1]; }
        if (xMax === xMin) xMax = xMin + 1;

        var yMin = 0, yMax = Math.max.apply(null, ys);
        if (yAxis.fixed) { yMin = yAxis.fixed[0]; yMax = yAxis.fixed[1]; }
        if (yMax === yMin) yMax = yMin + 1;

        var xThreshold = xAxis.fixed ? (xMin + xMax) / 2 : median(xs);
        var yThreshold = yAxis.fixed ? (yMin + yMax) / 2 : median(ys);
        if (!(xThreshold > xMin && xThreshold < xMax)) xThreshold = (xMin + xMax) / 2;
        if (!(yThreshold > yMin && yThreshold < yMax)) yThreshold = (yMin + yMax) / 2;

        function sx(v) {
            var t = (v - xMin) / (xMax - xMin);
            if (xAxis.sqrt) t = Math.sqrt(Math.max(0, Math.min(1, t)));
            return left + Math.max(0, Math.min(1, t)) * plotW;
        }
        function sy(v) {
            var t = (v - yMin) / (yMax - yMin);
            if (yAxis.sqrt) t = Math.sqrt(Math.max(0, Math.min(1, t)));
            return top + plotH - Math.max(0, Math.min(1, t)) * plotH;
        }

        var svg = create('svg', {
            viewBox: '0 0 ' + W + ' ' + H,
            role: 'img',
            'aria-label': 'Kvadrantkort over produkters kvalitet og popularitet'
        });
        svg.classList.add('quadrant-svg');

        var xLine = sx(xThreshold);
        var yLine = sy(yThreshold);

        // Baggrundsfarver: øverst = god kvalitet, nederst = dårlig kvalitet.
        svg.appendChild(create('rect', { x: left, y: top, width: Math.max(0, xLine - left), height: Math.max(0, yLine - top), fill: '#eef8f1' }));
        svg.appendChild(create('rect', { x: xLine, y: top, width: Math.max(0, left + plotW - xLine), height: Math.max(0, yLine - top), fill: '#e3f4ea' }));
        svg.appendChild(create('rect', { x: left, y: yLine, width: Math.max(0, xLine - left), height: Math.max(0, top + plotH - yLine), fill: '#fdf5f4' }));
        svg.appendChild(create('rect', { x: xLine, y: yLine, width: Math.max(0, left + plotW - xLine), height: Math.max(0, top + plotH - yLine), fill: '#fbeae8' }));

        svg.appendChild(create('rect', { x: left, y: top, width: plotW, height: plotH, fill: 'none', stroke: '#cfd8e0', 'stroke-width': 1 }));
        svg.appendChild(create('line', { x1: xLine, y1: top, x2: xLine, y2: top + plotH, stroke: '#8b97a3', 'stroke-width': 1, 'stroke-dasharray': '5 5' }));
        svg.appendChild(create('line', { x1: left, y1: yLine, x2: left + plotW, y2: yLine, stroke: '#8b97a3', 'stroke-width': 1, 'stroke-dasharray': '5 5' }));

        function text(str, attrs) {
            var t = create('text', attrs);
            t.textContent = str;
            return t;
        }

        // Kvadranttekster
        svg.appendChild(text(yAxis.high + ' · ' + xAxis.high, { x: left + plotW - 8, y: top + 17, 'text-anchor': 'end', fill: '#4e5c69', 'font-size': 11, 'font-weight': 600 }));
        svg.appendChild(text(yAxis.high + ' · ' + xAxis.low, { x: left + 8, y: top + 17, 'text-anchor': 'start', fill: '#4e5c69', 'font-size': 11, 'font-weight': 600 }));
        svg.appendChild(text(yAxis.low + ' · ' + xAxis.high, { x: left + plotW - 8, y: top + plotH - 9, 'text-anchor': 'end', fill: '#4e5c69', 'font-size': 11, 'font-weight': 600 }));
        svg.appendChild(text(yAxis.low + ' · ' + xAxis.low, { x: left + 8, y: top + plotH - 9, 'text-anchor': 'start', fill: '#4e5c69', 'font-size': 11, 'font-weight': 600 }));

        // Akseetiketter
        svg.appendChild(text(xAxis.label, { x: left + plotW / 2, y: H - 12, 'text-anchor': 'middle', fill: '#33404d', 'font-size': 12, 'font-weight': 600 }));
        svg.appendChild(text(yAxis.label, {
            x: 16, y: top + plotH / 2, 'text-anchor': 'middle', fill: '#33404d',
            'font-size': 12, 'font-weight': 600, transform: 'rotate(-90 16 ' + (top + plotH / 2) + ')'
        }));

        // Akseværdier ved delelinjen og yderkanterne
        var xLabelAttrs = { y: top + plotH + 17, 'text-anchor': 'middle', fill: '#8b97a3', 'font-size': 10 };
        var xLabelLeft = Object.assign({ x: left }, xLabelAttrs);
        var xLabelMid = Object.assign({ x: xLine }, xLabelAttrs);
        var xLabelRight = Object.assign({ x: left + plotW }, xLabelAttrs);
        svg.appendChild(text(xAxis.format(xMin), xLabelLeft));
        svg.appendChild(text(xAxis.format(xThreshold), xLabelMid));
        svg.appendChild(text(xAxis.format(xMax), xLabelRight));

        var yLabelAttrs = { x: left - 8, 'text-anchor': 'end', fill: '#8b97a3', 'font-size': 10, 'dominant-baseline': 'middle' };
        svg.appendChild(text(yAxis.format(yMin), Object.assign({ y: top + plotH }, yLabelAttrs)));
        svg.appendChild(text(yAxis.format(yThreshold), Object.assign({ y: yLine }, yLabelAttrs)));
        svg.appendChild(text(yAxis.format(yMax), Object.assign({ y: top }, yLabelAttrs)));

        // Prikker: anbefalede øverst, så deres ring ikke skjules.
        var ordered = visible.slice().sort(function (a, b) { return (a.isRecommended ? 1 : 0) - (b.isRecommended ? 1 : 0); });
        ordered.forEach(function (p) {
            var cx = sx(xAxis.get(p)) + hash(p.id) * 5;
            var cy = sy(yAxis.get(p)) + hash(p.id + 17) * 5;
            var radius = 5 + Math.min(p.reviewCount || 0, 12) * 0.45;
            var circle = create('circle', {
                cx: cx.toFixed(1),
                cy: cy.toFixed(1),
                r: radius.toFixed(1),
                fill: scoreColor(sustainabilityOf(p)),
                'fill-opacity': 0.82,
                stroke: p.isRecommended ? '#14607a' : '#ffffff',
                'stroke-width': p.isRecommended ? 2.5 : 1,
                class: 'quadrant-point'
            });

            circle.addEventListener('mouseenter', function (evt) { showTooltip(tooltip, p, evt); });
            circle.addEventListener('mousemove', function (evt) { moveTooltip(tooltip, evt); });
            circle.addEventListener('mouseleave', function () { tooltip.hidden = true; });
            circle.addEventListener('click', function () {
                window.location.href = '/Products/Details/' + encodeURIComponent(p.slug);
            });

            svg.appendChild(circle);
        });

        holder.insertBefore(svg, tooltip);
    }

    function showTooltip(tooltip, p, evt) {
        var html = '<div class="fw-semibold">' + escapeHtml(p.name) + '</div>';
        var sub = [];
        if (p.brandName) sub.push(escapeHtml(p.brandName));
        if (p.categoryName) sub.push(escapeHtml(p.categoryName));
        if (sub.length) html += '<div class="text-muted small">' + sub.join(' · ') + '</div>';
        html += '<div class="mt-1 small"><strong>Bæredygtighed:</strong> ' + Math.round(sustainabilityOf(p)) + ' / 100</div>';
        html += '<div class="small"><strong>Kvalitet:</strong> ' + Math.round(p.score) + ' / 100</div>';
        html += '<div class="small"><strong>Popularitet:</strong> ' + Math.round(p.popularity) + ' point</div>';
        html += '<div class="small"><strong>Delbarhed:</strong> ' + Math.round(p.shareScore || 0) + ' / 100 – ' + escapeHtml(p.sharingLabel || '') + '</div>';
        if (p.priceText) html += '<div class="small"><strong>Pris:</strong> ' + escapeHtml(p.priceText) + '</div>';
        html += '<div class="small text-muted">' + (p.reviewCount === 1 ? '1 anmeldelse' : p.reviewCount + ' anmeldelser') + '</div>';
        if (p.isRecommended) html += '<div class="small mt-1"><span class="badge bg-success-subtle text-success-emphasis">GoodBad anbefaler</span></div>';
        html += '<div class="small text-muted mt-1">Klik for at åbne produktet</div>';
        tooltip.innerHTML = html;
        tooltip.hidden = false;
        moveTooltip(tooltip, evt);
    }

    function moveTooltip(tooltip, evt) {
        var rect = holder.getBoundingClientRect();
        var x = evt.clientX - rect.left + 14;
        var y = evt.clientY - rect.top + 14;
        var maxX = holder.clientWidth - tooltip.offsetWidth - 8;
        var maxY = holder.clientHeight - tooltip.offsetHeight - 8;
        tooltip.style.left = Math.max(4, Math.min(x, Math.max(4, maxX))) + 'px';
        tooltip.style.top = Math.max(4, Math.min(y, Math.max(4, maxY))) + 'px';
    }

    function onAxisChange() {
        // Kvalitet/pris på begge akser giver ingen mening; skift den anden akse væk.
        if (xSelect && ySelect && xSelect.value === 'price' && ySelect.value === 'price') {
            if (document.activeElement === xSelect) ySelect.value = 'sustainability';
            else xSelect.value = 'popularity';
        }
        draw();
    }

    if (xSelect) xSelect.addEventListener('change', onAxisChange);
    if (ySelect) ySelect.addEventListener('change', onAxisChange);

    draw();
})();
