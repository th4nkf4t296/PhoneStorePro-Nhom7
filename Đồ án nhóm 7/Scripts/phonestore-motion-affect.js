/* =====================================================================
   PHONESTORE PRO — Motion.dev Springs & affectUI Micro-Interactions
   Native ASP.NET MVC 5 runtime (zero external deps, GPU-only transforms).
   Respects app-level html[data-motion="off"] opt-out guard.
   ===================================================================== */
(function () {
    'use strict';

    function isMotionReduced() {
        if (typeof window.isPhoneStoreMotionReduced === 'function') {
            return window.isPhoneStoreMotionReduced();
        }
        return document.documentElement.getAttribute('data-motion') === 'off';
    }

    function escapeHtml(str) {
        return String(str == null ? '' : str)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    /* -----------------------------------------------------------------
       1. MOTION layoutId-STYLE SLIDING SPRING PILL
       Enhances .hero-model-switcher and .rev-range-pills automatically.
       ----------------------------------------------------------------- */
    function attachSlidingPill(host, itemSelector, activeClass) {
        if (!host || host.dataset.psSpringBound === '1') return;
        host.dataset.psSpringBound = '1';
        host.classList.add('ps-spring-pill-host');

        var pill = document.createElement('span');
        pill.className = 'ps-spring-pill';
        pill.setAttribute('aria-hidden', 'true');
        host.insertBefore(pill, host.firstChild);

        function placePill(immediate) {
            var active = host.querySelector(itemSelector + '.' + activeClass);
            if (!active || active.offsetWidth === 0) {
                pill.style.opacity = '0';
                return;
            }
            var x = active.offsetLeft;
            var y = active.offsetTop;
            var w = active.offsetWidth;
            var h = active.offsetHeight;

            if (immediate || isMotionReduced()) {
                var prev = pill.style.transition;
                pill.style.transition = 'none';
                pill.style.transform = 'translate3d(' + x + 'px,' + y + 'px,0)';
                pill.style.width = w + 'px';
                pill.style.height = h + 'px';
                pill.style.opacity = '1';
                void pill.offsetWidth;
                pill.style.transition = prev;
            } else {
                pill.style.transform = 'translate3d(' + x + 'px,' + y + 'px,0)';
                pill.style.width = w + 'px';
                pill.style.height = h + 'px';
                pill.style.opacity = '1';
            }
        }

        host.addEventListener('click', function (e) {
            var btn = e.target.closest(itemSelector);
            if (!btn) return;
            window.requestAnimationFrame(function () {
                placePill(false);
            });
        });

        // Observe class mutations so external JS updates also glide the pill.
        if (window.MutationObserver) {
            var mo = new MutationObserver(function () {
                window.requestAnimationFrame(function () {
                    placePill(false);
                });
            });
            mo.observe(host, { attributes: true, subtree: true, attributeFilter: ['class'] });
        }

        if (window.ResizeObserver) {
            var ro = new ResizeObserver(function () {
                placePill(true);
            });
            ro.observe(host);
        }

        window.requestAnimationFrame(function () {
            placePill(true);
        });
        if (document.fonts && document.fonts.ready) {
            document.fonts.ready.then(function () {
                placePill(true);
            });
        }
    }

    function initSlidingPills() {
        document.querySelectorAll('.hero-model-switcher').forEach(function (el) {
            attachSlidingPill(el, '.hero-switch-btn', 'active');
        });
        document.querySelectorAll('.rev-range-pills').forEach(function (el) {
            attachSlidingPill(el, '.rev-range-btn', 'is-active');
        });
    }

    /* -----------------------------------------------------------------
       2. OPTICAL SPOTLIGHT GLOW (Raycast-style pointer rim highlight)
       Note: Explicitly skips .voucher-3d-card so ticket notches stay pure.
       ----------------------------------------------------------------- */
    function initSpotlightCards() {
        var selector = '.phone-card, .bento-3d-card, .admin-3d-kpi';
        var rafId = null;
        var pending = null;

        document.addEventListener('pointermove', function (e) {
            if (isMotionReduced()) return;
            var card = e.target && e.target.closest ? e.target.closest(selector) : null;
            if (!card) return;
            pending = { card: card, x: e.clientX, y: e.clientY };
            if (rafId !== null) return;
            rafId = window.requestAnimationFrame(function () {
                rafId = null;
                if (!pending) return;
                var rect = pending.card.getBoundingClientRect();
                var px = pending.x - rect.left;
                var py = pending.y - rect.top;
                pending.card.style.setProperty('--spot-x', px.toFixed(1) + 'px');
                pending.card.style.setProperty('--spot-y', py.toFixed(1) + 'px');
                pending = null;
            });
        }, { passive: true });
    }

    /* -----------------------------------------------------------------
       3. affectUI ROLLING ODOMETER NUMBER COUNTERS
       Guarantees exact server-rendered text on completion (no ±1 drift).
       ----------------------------------------------------------------- */
    var vnFmt = null;
    try {
        vnFmt = new Intl.NumberFormat('vi-VN');
    } catch (e) {
        vnFmt = null;
    }

    function formatNumber(val) {
        var rounded = Math.round(val);
        return vnFmt ? vnFmt.format(rounded) : String(rounded);
    }

    function rollElement(el) {
        if (!el || el.dataset.odometerDone === '1') return;
        el.dataset.odometerDone = '1';

        var targetRaw = el.getAttribute('data-odometer-target');
        var originalText = el.textContent;
        var target = parseFloat(targetRaw);
        if (isNaN(target) || isMotionReduced()) {
            el.textContent = originalText;
            return;
        }

        var prefix = el.getAttribute('data-odometer-prefix') || '';
        var suffix = el.getAttribute('data-odometer-suffix') || '';
        var duration = parseInt(el.getAttribute('data-odometer-ms') || '820', 10);
        var start = performance.now();

        // Preserve any trailing child element (e.g. <span>đơn</span>) cleanly.
        var textTarget = el;
        var numNode = el.querySelector('.odometer-val');
        if (numNode) {
            textTarget = numNode;
            originalText = numNode.textContent;
        }

        function tick(now) {
            var t = Math.min(1, (now - start) / duration);
            // Smooth spring-like ease-out-expo
            var eased = t === 1 ? 1 : 1 - Math.pow(2, -10 * t);
            var current = target * eased;
            textTarget.textContent = prefix + formatNumber(current) + suffix;
            if (t < 1) {
                window.requestAnimationFrame(tick);
            } else {
                textTarget.textContent = originalText;
            }
        }

        window.requestAnimationFrame(tick);
    }

    function initOdometers() {
        var nodes = document.querySelectorAll('[data-odometer-target]');
        if (!nodes.length) return;
        if (isMotionReduced() || !window.IntersectionObserver) {
            nodes.forEach(function (n) { n.dataset.odometerDone = '1'; });
            return;
        }
        var io = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    rollElement(entry.target);
                    io.unobserve(entry.target);
                }
            });
        }, { threshold: 0.25 });

        nodes.forEach(function (n) { io.observe(n); });
    }

    function pulseBadge(el) {
        if (!el || isMotionReduced()) return;
        el.classList.remove('ps-badge-pop');
        void el.offsetWidth;
        el.classList.add('ps-badge-pop');
    }

    /* -----------------------------------------------------------------
       4. affectUI STATEFUL MORPHING SVG CHECKMARK
       ----------------------------------------------------------------- */
    var CHECK_SVG =
        '<svg class="affect-check-svg" viewBox="0 0 20 20" width="16" height="16" aria-hidden="true">' +
        '<path d="M4.5 10.5l3.6 3.6 7.4-8.1" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round" />' +
        '</svg>';

    function morphSuccess(btnEl, doneText, resetHtml, ms) {
        if (!btnEl) return;
        if (btnEl.__affectResetTimer) {
            clearTimeout(btnEl.__affectResetTimer);
        }
        var origClasses = btnEl.dataset.affectOrigClass || (btnEl.classList.contains('btn-danger') ? 'btn-danger' : '');
        btnEl.dataset.affectOrigClass = origClasses;

        if (origClasses === 'btn-danger') {
            btnEl.classList.remove('btn-danger');
            btnEl.classList.add('btn-success');
        }
        btnEl.classList.add('is-affect-done');
        btnEl.innerHTML = CHECK_SVG + '<span>' + escapeHtml(doneText || 'Hoàn tất') + '</span>';

        var wait = typeof ms === 'number' ? ms : 1800;
        btnEl.__affectResetTimer = setTimeout(function () {
            btnEl.classList.remove('is-affect-done');
            if (origClasses === 'btn-danger') {
                btnEl.classList.remove('btn-success');
                btnEl.classList.add('btn-danger');
            }
            if (typeof resetHtml === 'string') {
                btnEl.innerHTML = resetHtml;
            }
            btnEl.__affectResetTimer = null;
        }, wait);
    }

    /* -----------------------------------------------------------------
       5. affectUI LIVE AI AGENT REASONING TRACE
       Displays stepped agent progress during /ChatAI/TuVanAI, then
       collapses smoothly into a toggleable summary pill.
       ----------------------------------------------------------------- */
    function createAgentTrace($container, query) {
        var startTs = performance.now();
        var steps = [
            { label: 'Đọc nhu cầu & ngân sách', tag: 'intent' },
            { label: 'Truy vấn kho máy SQL', tag: 'catalog.search' },
            { label: 'Tổng hợp tư vấn Gemini AI', tag: 'synthesize' }
        ];

        var el = document.createElement('div');
        el.className = 'affect-trace-card is-running';
        el.setAttribute('role', 'status');
        el.setAttribute('aria-live', 'polite');

        var stepsHtml = steps.map(function (s, idx) {
            var cls = idx === 0 ? 'is-active' : 'is-pending';
            return (
                '<div class="affect-step-row ' + cls + '" data-step-idx="' + idx + '">' +
                '<span class="affect-step-icon">' +
                '<span class="affect-dot"></span>' +
                CHECK_SVG +
                '</span>' +
                '<span class="affect-step-label">' + escapeHtml(s.label) + '</span>' +
                '<span class="affect-step-tag">' + escapeHtml(s.tag) + '</span>' +
                '</div>'
            );
        }).join('');

        el.innerHTML =
            '<button type="button" class="affect-trace-header" aria-expanded="true">' +
            '<span class="affect-trace-pulse" aria-hidden="true"></span>' +
            '<span class="affect-trace-title affect-shimmer-text">Đang xử lý yêu cầu...</span>' +
            '<span class="affect-trace-meta">3 bước</span>' +
            '<i class="fa-solid fa-chevron-down affect-trace-chevron" aria-hidden="true"></i>' +
            '</button>' +
            '<div class="affect-trace-steps"><div class="affect-trace-steps-inner">' +
            stepsHtml +
            '</div></div>';

        var headerBtn = el.querySelector('.affect-trace-header');
        var titleEl = el.querySelector('.affect-trace-title');
        var metaEl = el.querySelector('.affect-trace-meta');

        headerBtn.addEventListener('click', function () {
            var collapsed = el.classList.toggle('is-collapsed');
            headerBtn.setAttribute('aria-expanded', collapsed ? 'false' : 'true');
        });

        if ($container && $container.append) {
            $container.append(el);
            if ($container[0]) $container.scrollTop($container[0].scrollHeight);
        } else if ($container && $container.appendChild) {
            $container.appendChild(el);
        }

        function setStepState(idx, state) {
            var row = el.querySelector('[data-step-idx="' + idx + '"]');
            if (!row) return;
            row.classList.remove('is-pending', 'is-active', 'is-done');
            row.classList.add('is-' + state);
        }

        var t1 = setTimeout(function () {
            setStepState(0, 'done');
            setStepState(1, 'active');
        }, 180);

        var t2 = setTimeout(function () {
            setStepState(1, 'done');
            setStepState(2, 'active');
        }, 480);

        var finished = false;
        return {
            el: el,
            finish: function (failed) {
                if (finished) return;
                finished = true;
                clearTimeout(t1);
                clearTimeout(t2);
                var secs = Math.max(0.2, (performance.now() - startTs) / 1000).toFixed(1);
                el.classList.remove('is-running');
                titleEl.classList.remove('affect-shimmer-text');

                if (failed) {
                    el.classList.add('is-error');
                    titleEl.textContent = 'Không thể kết nối máy chủ AI';
                    metaEl.textContent = secs + 's';
                    return;
                }

                setStepState(0, 'done');
                setStepState(1, 'done');
                setStepState(2, 'done');
                el.classList.add('is-complete', 'is-collapsed');
                headerBtn.setAttribute('aria-expanded', 'false');
                titleEl.textContent = 'Đã phân tích';
                metaEl.textContent = '3 bước • ' + secs + 's';
            }
        };
    }

    function boot() {
        initSlidingPills();
        initSpotlightCards();
        initOdometers();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', boot);
    } else {
        boot();
    }

    window.PhoneStoreMotion = {
        initSlidingPills: initSlidingPills,
        initSpotlightCards: initSpotlightCards,
        initOdometers: initOdometers,
        rollElement: rollElement,
        pulseBadge: pulseBadge,
        morphSuccess: morphSuccess,
        createAgentTrace: createAgentTrace
    };
})();
