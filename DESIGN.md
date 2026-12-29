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

## 2. Typography & Tabular Precision (`frontend-design`)
- **Two-Family Vietnamese-Native Pairing**:
  - **Display & Numeric (`--ps-font-display`)**: `Bricolage Grotesque` (weights `600/700/800`, fallback `Be Vietnam Pro`) for display headings (`h1–h3`, `.hero-headline`, `.display-6`), KPI counters, prices, and voucher codes (`letter-spacing: -0.028em`, `text-wrap: balance`).
  - **UI & Body (`--ps-font-body`)**: `Be Vietnam Pro` (weights `400–800`) for body copy, labels, navigation, inputs, and `.phone-title` (`text-wrap: pretty`, `max-width <= 58ch`).
- **Numeric Precision**: `font-variant-numeric: tabular-nums` and `white-space: nowrap` on every price tag, flyout item price, cart stepper, voucher savings, and dashboard KPI so digits never jitter or wrap `₫` onto a second line.
- **Hardware-Gallery Radius Hierarchy**: `14px` architectural brand wall shell (`box-shadow: none`) and smartphone product cards (`.phone-card`), `12px` notched ticket vouchers (`.voucher-3d-card` with theme-aware semicircular perforation notches), `10px` inner media plinths and brand tiles.
- **Hero Atmosphere & Restraint**: Subtle machined-metal SVG grain overlay (`opacity: 0.035`), titanium-ice gradient accent (`#fff → #bae6fd → #38bdf8`) instead of rainbow text, single choreographed load sequence (`.hero-stagger > *` gated solely by `html[data-motion="off"]`), visible `:focus-visible` keyboard outlines, and plain sentence-case active-voice microcopy without self-announcing UI chrome.

## 3. Optical Brandmark Specification (`logo-design-skill`)
- **Asset**: [`phonestore-pro-mark.svg`](Đồ án nhóm 7/Images/brand/phonestore-pro-mark.svg) (`48×48` viewBox, reused via inline SVG `<symbol id="ps-brandmark">`).
- **Construction**: Squircle housing with deep-sapphire-to-cyan gradient, geometric `'P'` stem, optically balanced camera-aperture counter, and upper-right specular node.
- **Scale & Legibility**: Counter stays crisp down to `16×16` favicon scale; brand wordmark stays single-line in both Storefront and Admin headers.

## 4. Dual-Buffer Procedural PixelFX, Motion Springs & affectUI Micro-Interactions
- **PixelFX Engine**: [`phonestore-pixelfx.js`](Đồ án nhóm 7/Scripts/phonestore-pixelfx.js) using quantized `4px` grid snapping, **120Hz fixed-timestep simulation**, and **two passes** (Color + additive Light Bloom).
- **Motion.dev × affectUI Engine**: [`phonestore-motion-affect.js`](Đồ án nhóm 7/Scripts/phonestore-motion-affect.js) (`?v=2026v12`) bringing CSS `linear()` springs (`--ps-spring-snappy`, `--ps-spring-gentle`, `--ps-spring-bouncy`), `layoutId`-style sliding spring pills on `.hero-model-switcher` & `.rev-range-pills`, optical cursor spotlight rims on `.phone-card`/`.bento-3d-card`/`.admin-3d-kpi`, rolling odometer counters with exact server-text settle, stateful stroke-draw SVG checkmark button morphs, and the **affectUI live AI Agent Reasoning Trace card** inside `#aiChatWindow` (theme-safe in Light & Midnight Dark).
- **Restraint**: All loops, springs, spotlights, and trace shimmers are GPU-only (`transform`, `opacity`) and pause cleanly under app-level `html[data-motion="off"]`.

## 5. Deslop & Engineering Guardrails (`deslop-please` + `ponytail` + `impeccable`)
- **Zero inline theme leaks**: No `style="background:..."` or `style="border-color:... !important"` inside `.cshtml` views; use semantic classes (`.bento-soft-accent`, `.detail-price-panel`, `.menu-flyout-title`, `.menu-flyout-price`).
- **Single deep theme module**: `Content/phonestore-next.css?v=2026v12` always loads right before `</head>` AFTER inline `<style>` in both `_Layout.cshtml` and `_LayoutAdmin.cshtml`.
- **Zero dark-mode blind spots**: Custom non-Bootstrap surfaces (`.antigravity-*`, `.otp-glass-*`, `.menu-level-3`, `.badge-tragop`, `.cmp-combo-*`, `.order-step-item`, `.api-*`, `.ps-drawer-*`, `.mobile-*`, `.cart-*`, `.checkout-confirm-dialog`) are explicitly mapped to semantic tokens.
- **Zero regressions**: Preserve 100% of ASP.NET MVC 5 routes, rubric controls, 3D `.glb`, VietQR, OTP, Gemini AI, Web API, and Admin CRUD transactional safety.
