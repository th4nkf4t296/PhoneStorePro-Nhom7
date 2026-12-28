(function (global) {
    'use strict';

    function isMotionOff() {
        return !!(global.document && global.document.documentElement && global.document.documentElement.getAttribute('data-motion') === 'off');
    }
    var STEP = 1 / 120; // Fixed 120Hz simulation step (patch-gg/pixelfx pattern)
    var CELL = 4;       // Quantized pixel grid cell size in CSS px

    var PRESETS = {
        cartBurst: {
            count: 26,
            speedMin: 95,
            speedMax: 240,
            gravity: 320,
            drag: 0.965,
            decayMin: 1.5,
            decayMax: 2.4,
            colors: ['#38bdf8', '#2563eb', '#10b981', '#e0f2fe'],
            shockwave: true,
            ringColor: '#38bdf8',
            shape: 'pixel'
        },
        voucherSpark: {
            count: 28,
            speedMin: 110,
            speedMax: 270,
            gravity: 260,
            drag: 0.96,
            decayMin: 1.35,
            decayMax: 2.1,
            colors: ['#fbbf24', '#f59e0b', '#f43f5e', '#ffffff'],
            shockwave: false,
            upwardBias: -95,
            shape: 'star'
        },
        levelUpAura: {
            count: 38,
            speedMin: 120,
            speedMax: 320,
            gravity: 210,
            drag: 0.968,
            decayMin: 1.1,
            decayMax: 1.85,
            colors: ['#fbbf24', '#38bdf8', '#a855f7', '#10b981', '#ffffff'],
            shockwave: true,
            ringColor: '#fbbf24',
            shape: 'mixed'
        },
        clickRipple: {
            count: 8,
            speedMin: 55,
            speedMax: 120,
            gravity: 140,
            drag: 0.92,
            decayMin: 3.4,
            decayMax: 4.6,
            colors: ['#ffffff', '#38bdf8', '#bae6fd'],
            shockwave: false,
            shape: 'pixel'
        }
    };

    var overlayCanvas = null;
    var overlayCtx = null;
    var particles = [];
    var rings = [];
    var rafId = null;
    var lastTime = 0;
    var accum = 0;
    var mountedLoops = [];

    function quantize(v) {
        return Math.round(v / CELL) * CELL;
    }

    function ensureOverlay() {
        if (!overlayCanvas) {
            overlayCanvas = global.document.getElementById('pixelFxCanvas');
            if (!overlayCanvas) {
                overlayCanvas = global.document.createElement('canvas');
                overlayCanvas.id = 'pixelFxCanvas';
                overlayCanvas.setAttribute('aria-hidden', 'true');
                overlayCanvas.style.cssText = 'position:fixed;inset:0;width:100%;height:100%;pointer-events:none;z-index:2150;';
                global.document.body.appendChild(overlayCanvas);
            }
            overlayCtx = overlayCanvas.getContext('2d', { alpha: true });
            resizeOverlay();
            global.addEventListener('resize', resizeOverlay, { passive: true });
        }
        return overlayCtx;
    }

    function resizeOverlay() {
        if (!overlayCanvas || !overlayCtx) return;
        var dpr = Math.min(global.devicePixelRatio || 1, 2);
        overlayCanvas.width = Math.round(global.innerWidth * dpr);
        overlayCanvas.height = Math.round(global.innerHeight * dpr);
        overlayCtx.setTransform(dpr, 0, 0, dpr, 0, 0);
        overlayCtx.imageSmoothingEnabled = false;
    }

    function stepSimulation(dt) {
        var nextParticles = [];
        for (var i = 0; i < particles.length; i++) {
            var p = particles[i];
            p.vx *= p.drag;
            p.vy = p.vy * p.drag + p.gravity * dt;
            p.x += p.vx * dt;
            p.y += p.vy * dt;
            p.life -= p.decay * dt;
            if (p.life > 0.02) nextParticles.push(p);
        }
        particles = nextParticles;

        var nextRings = [];
        for (var j = 0; j < rings.length; j++) {
            var r = rings[j];
            r.radius += r.speed * dt;
            r.life -= r.decay * dt;
            if (r.life > 0.02) nextRings.push(r);
        }
        rings = nextRings;
    }

    function drawDualBufferOverlay() {
        if (!overlayCtx) return;
        overlayCtx.clearRect(0, 0, global.innerWidth, global.innerHeight);

        // Pass 1: Color Buffer (crisp quantized pixels)
        overlayCtx.save();
        overlayCtx.globalCompositeOperation = 'source-over';
        for (var i = 0; i < particles.length; i++) {
            var p = particles[i];
            var px = quantize(p.x);
            var py = quantize(p.y);
            var sz = Math.max(CELL, Math.round(p.size / CELL) * CELL);
            overlayCtx.globalAlpha = Math.max(0, Math.min(1, p.life));
            overlayCtx.fillStyle = p.color;

            if (p.shape === 'star' && p.life > 0.4) {
                overlayCtx.fillRect(px - sz, py, sz * 3, sz);
                overlayCtx.fillRect(px, py - sz, sz, sz * 3);
            } else {
                overlayCtx.fillRect(px, py, sz, sz);
            }
        }

        // Quantized expanding pixel rings
        for (var r = 0; r < rings.length; r++) {
            var ring = rings[r];
            var steps = 16;
            overlayCtx.globalAlpha = Math.max(0, Math.min(0.85, ring.life));
            overlayCtx.fillStyle = ring.color;
            for (var s = 0; s < steps; s++) {
                var a = (Math.PI * 2 * s) / steps;
                var rx = quantize(ring.x + Math.cos(a) * ring.radius);
                var ry = quantize(ring.y + Math.sin(a) * ring.radius);
                overlayCtx.fillRect(rx, ry, CELL, CELL);
            }
        }
        overlayCtx.restore();

        // Pass 2: Light Bloom Buffer (additive pixel halo pass)
        overlayCtx.save();
        overlayCtx.globalCompositeOperation = 'lighter';
        for (var k = 0; k < particles.length; k++) {
            var q = particles[k];
            if (q.life < 0.15) continue;
            var qx = quantize(q.x);
            var qy = quantize(q.y);
            overlayCtx.globalAlpha = Math.min(0.32, q.life * 0.34);
            overlayCtx.fillStyle = q.color;
            overlayCtx.fillRect(qx - CELL, qy - CELL, CELL * 3, CELL * 3);
        }
        overlayCtx.restore();
    }

    function overlayLoop(now) {
        rafId = null;
        if (isMotionOff() || (particles.length === 0 && rings.length === 0)) {
            if (overlayCtx) overlayCtx.clearRect(0, 0, global.innerWidth, global.innerHeight);
            lastTime = 0;
            accum = 0;
            return;
        }

        if (!lastTime) lastTime = now;
        var frameDt = Math.min(0.05, Math.max(0, (now - lastTime) / 1000));
        lastTime = now;
        accum += frameDt;

        while (accum >= STEP) {
            stepSimulation(STEP);
            accum -= STEP;
        }

        drawDualBufferOverlay();
        rafId = global.requestAnimationFrame(overlayLoop);
    }

    function play(presetName, clientX, clientY, opts) {
        if (isMotionOff()) return;
        ensureOverlay();
        if (!overlayCtx) return;

        var cfg = PRESETS[presetName] || PRESETS.cartBurst;
        var o = opts || {};
        var colors = (o.colors && o.colors.length) ? o.colors : cfg.colors;
        var count = o.count || cfg.count;

        for (var i = 0; i < count; i++) {
            var angle = (Math.PI * 2 * i) / count + (Math.random() - 0.5) * 0.45;
            var speed = cfg.speedMin + Math.random() * (cfg.speedMax - cfg.speedMin);
            var shape = cfg.shape === 'mixed' ? (i % 2 === 0 ? 'star' : 'pixel') : cfg.shape;
            particles.push({
                x: clientX,
                y: clientY,
                vx: Math.cos(angle) * speed,
                vy: Math.sin(angle) * speed + (cfg.upwardBias || -35),
                gravity: cfg.gravity,
                drag: cfg.drag,
                size: (i % 3 === 0) ? CELL * 1.5 : CELL,
                life: 1,
                decay: cfg.decayMin + Math.random() * (cfg.decayMax - cfg.decayMin),
                color: colors[i % colors.length],
                shape: shape
            });
        }

        if (cfg.shockwave) {
            rings.push({
                x: clientX,
                y: clientY,
                radius: 6,
                speed: 195,
                life: 0.9,
                decay: 2.3,
                color: cfg.ringColor || colors[0]
            });
        }

        if (!rafId) {
            lastTime = 0;
            accum = 0;
            rafId = global.requestAnimationFrame(overlayLoop);
        }
    }

    // Pure time-based loop draw(p, t) for ambient strip canvases
    function mountLoop(canvas) {
        if (isMotionOff() || !canvas) return;
        var ctx = canvas.getContext('2d', { alpha: true });
        if (!ctx) return;

        var isVisible = true;
        var loopRaf = null;
        var width = 0;
        var height = 0;
        var dots = [];
        for (var i = 0; i < 12; i++) {
            dots.push({
                phase: (i / 12) * Math.PI * 2,
                speed: 0.45 + (i % 4) * 0.18,
                xSeed: ((i * 37) % 100) / 100,
                color: (i % 3 === 0) ? '#38bdf8' : ((i % 3 === 1) ? '#fbbf24' : '#ffffff')
            });
        }

        function resizeLoop() {
            var rect = canvas.getBoundingClientRect();
            if (rect.width <= 0 || rect.height <= 0) return;
            var dpr = Math.min(global.devicePixelRatio || 1, 2);
            width = rect.width;
            height = rect.height;
            canvas.width = Math.round(width * dpr);
            canvas.height = Math.round(height * dpr);
            ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
            ctx.imageSmoothingEnabled = false;
        }

        function renderAt(now) {
            loopRaf = null;
            if (!isVisible || global.document.hidden || width <= 0 || height <= 0) return;
            var t = now / 1000;
            ctx.clearRect(0, 0, width, height);

            for (var i = 0; i < dots.length; i++) {
                var d = dots[i];
                var cycle = (t * d.speed + d.phase) % 1;
                var px = Math.round((d.xSeed * width) / 3) * 3;
                var py = Math.round(((1 - cycle) * height) / 3) * 3;
                var alpha = Math.sin(cycle * Math.PI) * 0.45;
                if (alpha <= 0.02) continue;

                ctx.fillStyle = d.color;
                ctx.globalAlpha = alpha;
                ctx.fillRect(px, py, 3, 3);
            }

            loopRaf = global.requestAnimationFrame(renderAt);
        }

        resizeLoop();
        if ('ResizeObserver' in global) {
            new ResizeObserver(resizeLoop).observe(canvas);
        }
        if ('IntersectionObserver' in global) {
            new IntersectionObserver(function (entries) {
                entries.forEach(function (entry) {
                    isVisible = entry.isIntersecting;
                    if (isVisible && !loopRaf) loopRaf = global.requestAnimationFrame(renderAt);
                });
            }, { threshold: 0.05 }).observe(canvas);
        }
        global.document.addEventListener('visibilitychange', function () {
            if (!global.document.hidden && isVisible && !loopRaf) {
                loopRaf = global.requestAnimationFrame(renderAt);
            }
        });

        mountedLoops.push(canvas);
        loopRaf = global.requestAnimationFrame(renderAt);
    }

    function initAll() {
        global.document.querySelectorAll('canvas[data-pixelfx-loop]').forEach(mountLoop);
        global.document.addEventListener('click', function (e) {
            if (isMotionOff()) return;
            var btn = e.target && e.target.closest ? e.target.closest('.btn-primary, .btn-danger, .btn-warning') : null;
            if (!btn || btn.disabled || btn.classList.contains('disabled')) return;
            if (btn.id === 'headerCartBtn') return; // Reserved for stronger cartBurst
            var cx = e.clientX || (btn.getBoundingClientRect().left + btn.offsetWidth / 2);
            var cy = e.clientY || (btn.getBoundingClientRect().top + btn.offsetHeight / 2);
            play('clickRipple', cx, cy);
        });
    }

    if (global.document.readyState === 'loading') {
        global.document.addEventListener('DOMContentLoaded', initAll);
    } else {
        initAll();
    }

    global.PixelFX = {
        play: play,
        mountLoop: mountLoop,
        presets: PRESETS
    };

    // Backward-compatible wrapper used by cart landing
    global.PhoneStoreFX = {
        burst: function (x, y, colors) {
            play('cartBurst', x, y, { colors: colors });
        }
    };
})(window);
