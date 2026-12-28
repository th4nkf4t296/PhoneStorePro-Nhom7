# DESIGN.md — PhoneStore Pro Design System & Brand Craft

## 1. Visual Identity & Point of View
- **Storefront Surface (`Customer`)**: Precision Sapphire Light (`#f8fafc` canvas, crisp `#ffffff` surfaces, `#070b14` ink, electric sapphire `#2563eb` / `#1d4ed8` accents, crimson `#e11d48` pricing hierarchy). High clarity for flagship hardware comparison without decorative clutter.
- **Admin Console (`Admin`)**: Dual-theme switchable workspace — **Web Chính Light (`phonestore`)** and **Obsidian Dark (`obsidian`, `#08090d` / `#121724`)** with luminous multi-series Chart.js analytics.

## 2. Typography & Tabular Precision
- **UI & Headings**: `Be Vietnam Pro`, `Plus Jakarta Sans`, sans-serif (`text-wrap: balance` on headings, `text-wrap: pretty` on body copy).
- **Numeric / Price / KPI Displays**: `Space Grotesk` with `font-variant-numeric: tabular-nums` on every price tag, cart stepper, voucher savings, and dashboard metric so digits never jitter on AJAX updates.

## 3. Optical Brandmark Specification (`logo-design-skill`)
- **Asset**: [`phonestore-pro-mark.svg`](Đồ án nhóm 7/Images/brand/phonestore-pro-mark.svg) (`48×48` viewBox, reused via inline SVG `<symbol id="ps-brandmark">`).
- **Construction**: Squircle housing with deep-sapphire-to-cyan gradient, minimalist geometric `'P'` stem (`stroke-width: 4.4`), optically balanced camera-aperture counter (`r=7.5` + cyan core `r=2.7`), and upper-right specular node.
- **Scale & Legibility**: Counter stays open down to `16×16` browser favicon scale; brand wordmark (`PhoneStorePro`) stays locked on a single line (`white-space: nowrap`) in both Storefront and Admin headers.

## 4. Dual-Buffer Procedural PixelFX (`patch-gg/pixelfx`)
- **Engine**: [`phonestore-pixelfx.js`](Đồ án nhóm 7/Scripts/phonestore-pixelfx.js) using quantized `4px` grid snapping, **120Hz fixed-timestep simulation** (`1/120s`), and **two passes** (Color Buffer + additive `'lighter'` Light Bloom Buffer).
- **Triggers**:
  - `cartBurst`: Item landing in header cart badge after GSAP parabolic flight.
  - `voucherSpark`: Voucher applied or copied successfully (`TECH200K`).
  - `levelUpAura`: Lucky Wheel prize win & celebration moments.
  - `clickRipple`: Subtle tactile 8-pixel burst on primary CTA clicks.
  - `ambientEmber`: Time-driven `draw(t)` shimmer loop inside hero flagship eyebrow & Lucky Spin FAB.
- **Restraint**: All PixelFX animations halt cleanly under `prefers-reduced-motion: reduce`, when scrolled off-screen (`IntersectionObserver`), or when tabs are hidden.

## 5. Impeccable Audit Guardrails (`pbakaus/impeccable`)
- Zero full-page reload jumps on Storefront add-to-cart, quick-view, variant updates, catalog filtering, or voucher checks.
- Zero broken words or wrapped counters inside Admin sidebar (`white-space: nowrap` on nav labels & count pills).
- Zero horizontal table clipping on desktop `1280×720` Cart view (`XemGioHang.cshtml`) and zero document horizontal overflow (`scrollWidth <= innerWidth`).
- Consistent active SQL promotional codes across UI copy (`TECH200K`) rather than stale placeholder strings.
