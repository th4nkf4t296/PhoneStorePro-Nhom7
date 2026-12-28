# DESIGN.md — PhoneStore Pro Dual-Theme Design System

Synthesized from **Apple** (photography-first gallery clarity, light pearl/parchment surfaces, restrained Action Blue), **Linear** (near-black obsidian canvas, 4-step elevation ladder, 1px hairline borders), and **Raycast** (tactile command-palette surfaces, crisp specular edges, high-contrast status chips).

## 1. Dual-Theme Surface Architecture

### Light Mode — Apple Pearl Titanium (`data-store-theme="light"` / `data-admin-theme="phonestore"`)
| Token | Value | Role |
| --- | --- | --- |
| `--ps-canvas` | `#f5f5f7` | Apple parchment gallery canvas |
| `--ps-surface-1` | `#ffffff` | Primary product cards, forms, panels |
| `--ps-surface-2` | `#f8fafc` | Nested strips, table headers, subtle pills |
| `--ps-surface-3` | `#eff6ff` | Active soft accent tint |
| `--ps-surface-4` | `#e2e8f0` | Structural tracks and dividers |
| `--ps-ink-1` | `#1d1d1f` | Headings & primary product copy |
| `--ps-ink-2` | `#334155` | Body copy & form labels |
| `--ps-ink-muted` | `#526072` | Secondary metadata (WCAG AA `>= 4.5:1`) |
| `--ps-accent` | `#0066cc` | Single quiet Action Blue (Apple-inspired) |
| `--ps-price` | `#e11d48` | High-contrast pricing crimson |
| `--ps-border` | `rgba(15, 23, 42, 0.11)` | Subtle gallery hairline |

### Dark Mode — Linear Obsidian × Raycast Craft (`data-store-theme="midnight"` / `data-admin-theme="obsidian"`)
| Token | Value | Role |
| --- | --- | --- |
| `--ps-canvas` | `#05070e` | Deep obsidian canvas with subtle aurora glow |
| `--ps-surface-1` | `#0d111c` | Primary elevated cards, drawers, dialogs |
| `--ps-surface-2` | `#131929` | Nested controls, inputs, headers, KPI tiles |
| `--ps-surface-3` | `#1b243b` | Hover / active chips, table headers |
| `--ps-surface-4` | `#222d47` | Deepest lifted layer & tracks |
| `--ps-ink-1` | `#f7f8f8` | Crisp headings & primary values |
| `--ps-ink-2` | `#d0d6e0` | Body copy & form labels |
| `--ps-ink-muted` | `#94a3b8` | Secondary metadata (WCAG AA on `#0d111c`) |
| `--ps-accent` | `#2997ff` | Dark-mode Action Blue (Apple/Linear) |
| `--ps-price` | `#fb7185` | Luminous pricing coral |
| `--ps-border` | `rgba(255, 255, 255, 0.10)` | Linear 1px hairline border |
| `--ps-border-strong` | `rgba(255, 255, 255, 0.18)` | Menus, auth glass, modals |
| `--ps-specular-top` | `rgba(255, 255, 255, 0.08)` | Raycast top inner glass sheen |
| `--ps-studio-pad` | `#f5f8fd → #e4ecf8` | Titanium-mist plinth for white-bg phone PNGs |

> **Print Exception:** `Admin/InHoaDon.cshtml` remains intentionally pure-white print paper regardless of theme preference.

## 2. Typography & Tabular Precision
- **UI & Headings**: `Be Vietnam Pro`, `Plus Jakarta Sans`, sans-serif (`letter-spacing: -0.026em` on headings, `text-wrap: balance`, `text-wrap: pretty` on body copy).
- **Numeric / Price / KPI Displays**: `Space Grotesk` with `font-variant-numeric: tabular-nums` and `white-space: nowrap` on every price tag, flyout item price, cart stepper, voucher savings, and dashboard KPI so digits never jitter or wrap `₫` onto a second line.

## 3. Optical Brandmark Specification (`logo-design-skill`)
- **Asset**: [`phonestore-pro-mark.svg`](Đồ án nhóm 7/Images/brand/phonestore-pro-mark.svg) (`48×48` viewBox, reused via inline SVG `<symbol id="ps-brandmark">`).
- **Construction**: Squircle housing with deep-sapphire-to-cyan gradient, geometric `'P'` stem, optically balanced camera-aperture counter, and upper-right specular node.
- **Scale & Legibility**: Counter stays crisp down to `16×16` favicon scale; brand wordmark stays single-line in both Storefront and Admin headers.

## 4. Dual-Buffer Procedural PixelFX & Motion Craft
- **Engine**: [`phonestore-pixelfx.js`](Đồ án nhóm 7/Scripts/phonestore-pixelfx.js) using quantized `4px` grid snapping, **120Hz fixed-timestep simulation**, and **two passes** (Color + additive Light Bloom).
- **Triggers**: `cartBurst`, `voucherSpark`, `levelUpAura`, `clickRipple`, `ambientEmber`.
- **Restraint**: All CSS sheen sweeps and PixelFX loops are GPU-only (`transform`, `opacity`) and pause cleanly under `prefers-reduced-motion: reduce`, off-screen `IntersectionObserver`, or hidden tabs.

## 5. Deslop & Engineering Guardrails (`deslop-please` + `ponytail` + `impeccable`)
- **Zero inline theme leaks**: No `style="background:..."` or `style="border-color:... !important"` inside `.cshtml` views; use semantic classes (`.bento-soft-accent`, `.detail-price-panel`, `.menu-flyout-title`, `.menu-flyout-price`).
- **Single deep theme module**: `Content/phonestore-next.css?v=2026v6` always loads right before `</head>` AFTER inline `<style>` in both `_Layout.cshtml` and `_LayoutAdmin.cshtml`.
- **Zero dark-mode blind spots**: Custom non-Bootstrap surfaces (`.antigravity-*`, `.otp-glass-*`, `.menu-level-3`, `.badge-tragop`, `.cmp-combo-*`, `.order-step-item`, `.api-*`, `.ps-drawer-*`, `.mobile-*`, `.cart-*`, `.checkout-confirm-dialog`) are explicitly mapped to semantic tokens.
- **Zero regressions**: Preserve 100% of ASP.NET MVC 5 routes, rubric controls, 3D `.glb`, VietQR, OTP, Gemini AI, Web API, and Admin CRUD transactional safety.
