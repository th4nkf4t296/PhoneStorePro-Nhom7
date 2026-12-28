# PhoneStore Pro — Architecture & Dual-Theme Surface Knowledge Graph (`graphify-out`)

Generated for **Đồ án nhóm 7 (`PhoneStorePro`, ASP.NET MVC 5 + EF6)** using `graphify-8` (structured report + `graph.json`) and `deslop-please` (first-principles surface decoupling). Python is not installed in this environment, so this graph is emitted directly from static source inspection of the repository.

## 1. Executive Summary
- **Backend Controllers (8):** `CuaHangController`, `GioHangController`, `TaiKhoanController`, `AdminController`, `HomeController`, `ChatBotController`, `LuckySpinController`, `SanPhamApiController` (Web API)
- **Layouts (2):** `Views/Shared/_Layout.cshtml` (`data-store-theme="light|midnight"`), `Views/Shared/_LayoutAdmin.cshtml` (`data-admin-theme="phonestore|obsidian"`)
- **Razor Views (31):** 8 Customer Storefront, 5 Cart/Order, 6 Account/Auth/OTP, 13 Admin Backoffice (incl. `InHoaDon.cshtml` print surface), plus `_ViewStart.cshtml` (32 total `.cshtml` incl. layouts/partials)
- **Master Theme Layer:** `Content/phonestore-next.css?v=2026v6` (loaded LAST right before `</head>` in both layouts so it cleanly overrides inline defaults)

## 2. MVC, API & CSS Cascade Architecture

```mermaid
flowchart LR
    subgraph Data["Data Layer (EF6 + LocalDB)"]
        DB[("QL_CuaHangDienThoai\n43 SP / 10 DH")]
    end

    subgraph Ctrl["Controllers (8)"]
        CH["CuaHangController"]
        GH["GioHangController"]
        TK["TaiKhoanController"]
        AD["AdminController\n(Validate + Tx + Upload)"]
        HM["HomeController"]
        AI["ChatBotController"]
        LS["LuckySpinController"]
        API["SanPhamApiController"]
    end

    subgraph Layouts["Shared Layouts & CSS Cascade"]
        L1["_Layout.cshtml\ndata-store-theme=light|midnight"]
        L2["_LayoutAdmin.cshtml\ndata-admin-theme=phonestore|obsidian"]
        RM["responsive-master.css"]
        NEXT["phonestore-next.css?v=2026v6\n(Apple Light × Linear/Raycast Dark)"]
    end

    subgraph Surfaces["UI View Groups"]
        VC["Storefront Views (8)\nHome, Catalog, Detail, Compare,\nTrack, WebAPI, Feedback, Menu"]
        VG["Cart/Order Views (5)\nCart, Checkout, Success,\nHistory, OrderDetail"]
        VT["Auth/Account Views (6)\nLogin, Register, Forgot,\nReset, OTP, Profile"]
        VA["Admin Views (12 + Print)\nDashboard, CRUD, Orders,\nUsers, Vouchers, Feedback"]
    end

    DB --> CH & GH & TK & AD & API & AI & LS
    CH --> VC
    GH --> VG
    TK --> VT
    AD --> VA
    VC & VG & VT --> L1
    VA --> L2
    L1 --> RM --> NEXT
    L2 --> RM --> NEXT
```

## 3. Deslop Before vs. After (`deslop-please`)

```mermaid
flowchart TD
    subgraph Before["BEFORE — Sloppy / Fragmented Theme Surfaces"]
        B1["Inline hex style=background/border-color\n(TrangChu, ChiTiet, DanhSach, XemGioHang)"]
        B2["_Layout.cshtml hardcoded !important white\n(.antigravity-card, .menu-level-3 footer)"]
        B3["Bootstrap-only Midnight overrides\n(missed 25+ custom component classes)"]
        B4["Unconstrained flex price span\n(28.990.0 / 00₫ wrapping)"]
        B1 & B2 & B3 & B4 --> BF["Broken Dark Mode:\nWhite-on-white Login, Pale Menu Button,\nUnstyled Subviews & Wrapped Prices"]
    end

    subgraph After["AFTER — Deep Module & Narrow Semantic Interface"]
        A1["Semantic CSS hooks only\n(.bento-soft-accent, .detail-price-panel,\n.menu-flyout-title, .menu-flyout-price)"]
        A2["Unified Token Ladder\n(--ps-surface-0..4, --ps-ink-1..muted,\n--ps-border, --ps-accent, --ps-studio-pad)"]
        A3["Single Theme Engine\nContent/phonestore-next.css?v=2026v6\n(loaded last after inline <style>)"]
        A1 & A2 --> A3 --> AF["Consistent Apple Light × Linear/Raycast Dark\nacross all 31 views + 1-line tabular prices"]
    end
```

## 4. Complete 31-View Dark/Light Surface Audit Matrix

| View | Layout | Custom / Hardcoded Surfaces | Theme Coverage (`?v=2026v6`) |
| --- | --- | --- | --- |
| `CuaHang/TrangChu.cshtml` | `_Layout` | `.hero-3d-*`, `.brand-3d-tile`, `.bento-3d-card`, `.bento-soft-accent`, `.voucher-3d-card`, `.phone-card`, `.badge-tragop` | Full Light + Midnight |
| `CuaHang/DanhSachSanPham.cshtml` | `_Layout` | `.filter-sidebar-card`, `.list-group-item`, `.phone-card`, `.badge-tragop` | Full Light + Midnight (inline border removed) |
| `CuaHang/ChiTietSanPham.cshtml` | `_Layout` | `.stage-3d-wrapper`, `.main-img-3d-box`, `.detail-price-panel`, `.mobile-bottom-cta-bar` | Full Light + Midnight (inline bg removed) |
| `CuaHang/MenuPartial.cshtml` | `_Layout` | `.menu-level-2`, `.menu-level-3`, `.menu-footer-link a`, `.menu-flyout-price`, `.mobile-quick-*`, `.mobile-offcanvas-drawer` | Full Light + Midnight + non-wrapping prices |
| `CuaHang/SoSanhSanPham.cshtml` | `_Layout` | `.cmp-combo-card`, `.cmp-combo-listbox`, `.cmp-combo-option`, `.cmp-selected-chip`, `.compare-win-cell` | Full Light + Midnight |
| `CuaHang/TraCuuDonHang.cshtml` | `_Layout` | `.order-step-item`, `.order-step-item.is-done`, `.table-light` | Full Light + Midnight |
| `CuaHang/TraCuuWebApi.cshtml` | `_Layout` | `.api-tab-pills`, `.api-table-wrap thead th`, `.weather-kpi-tile`, `.json-console` | Full Light + Midnight |
| `CuaHang/GopYHeThong.cshtml` | `_Layout` | `.bg-white`, `.bg-light`, `.form-control`, `.form-select` | Full Light + Midnight |
| `GioHang/XemGioHang.cshtml` | `_Layout` | `.cart-row-unselected`, `.cart-variant-select`, `.cart-item-card`, `.table-light` | Full Light + Midnight (inline border removed) |
| `GioHang/DatHang.cshtml` | `_Layout` | `.checkout-field-hint`, `.is-invalid`, `.checkout-confirm-dialog` | Full Light + Midnight |
| `GioHang/DatHangThanhCong.cshtml` | `_Layout` | `.antigravity-stage`, `.antigravity-card`, `.ag-check-wrap.is-success` | Full Light + Midnight |
| `GioHang/LichSuDonHang.cshtml` | `_Layout` | `.bg-white`, `.table-light`, `.badge` | Full Light + Midnight |
| `GioHang/ChiTietDonHangKhach.cshtml` | `_Layout` | `.bg-white`, `.table-light` | Full Light + Midnight |
| `GioHang/GioHangPartial.cshtml` | `_Layout` | Header cart button & badge | Full Light + Midnight |
| `TaiKhoan/DangNhap.cshtml` | `_Layout` | `.antigravity-stage`, `.antigravity-card`, `.bg-light`, `.input-group-text` | Full Light + Midnight (User bug #1 fixed) |
| `TaiKhoan/DangKy.cshtml` | `_Layout` | `.antigravity-stage`, `.antigravity-card`, `.bg-light` | Full Light + Midnight |
| `TaiKhoan/QuenMatKhau.cshtml` | `_Layout` | `.antigravity-stage`, `.antigravity-card`, `.bg-light` | Full Light + Midnight |
| `TaiKhoan/DatLaiMatKhau.cshtml` | `_Layout` | `.antigravity-stage`, `.antigravity-card`, `.bg-light` | Full Light + Midnight |
| `TaiKhoan/XacThucOtp.cshtml` | `_Layout` | `.otp-glass-stage`, `.otp-glass-card`, `.otp-tile`, `.otp-center-square`, `.otp-icon-orb` | Full Light + Midnight |
| `TaiKhoan/ThongTinCaNhan.cshtml` | `_Layout` | `.bg-white`, `.bg-light`, `.form-control` | Full Light + Midnight |
| `Shared/_Layout.cshtml` | Root | `.main-header`, `.nav-2level-bar`, `.ps-cart-drawer`, `.ps-quickview-dialog`, `.ai-chat-*`, `.lucky-*`, `.site-footer` | Full Light + Midnight |
| `Shared/_LayoutAdmin.cshtml` | Root | `.admin-sidebar`, `.admin-topbar`, `.admin-content`, `.admin-3d-kpi`, `.admin-glass-card` | Full Light + Obsidian |
| `Admin/Index.cshtml` | `_LayoutAdmin` | `.chart-card-animated`, `.dash-kpi-number.is-revenue`, `.delta-pill`, `.cat-legend-item` | Full Light + Obsidian |
| `Admin/DanhSachSanPham.cshtml` | `_LayoutAdmin` | `.table`, `.admin-glass-card` | Full Light + Obsidian |
| `Admin/ThemSanPham.cshtml` | `_LayoutAdmin` | `.bg-white`, `.bg-light`, `.form-control`, `.form-select` | Full Light + Obsidian |
| `Admin/SuaSanPham.cshtml` | `_LayoutAdmin` | `.bg-white`, `.bg-light`, `.form-control`, `.form-select` | Full Light + Obsidian |
| `Admin/DanhSachDonHang.cshtml` | `_LayoutAdmin` | `.table`, `.badge` | Full Light + Obsidian |
| `Admin/ChiTietDonHang.cshtml` | `_LayoutAdmin` | `.bg-white`, `.table` | Full Light + Obsidian |
| `Admin/DanhSachLoai.cshtml` / `ThemLoai` / `SuaLoai` | `_LayoutAdmin` | `.bg-white`, `.bg-light`, `.table` | Full Light + Obsidian |
| `Admin/DanhSachThuongHieu.cshtml` / `ThemThuongHieu` / `SuaThuongHieu` | `_LayoutAdmin` | `.bg-white`, `.table` | Full Light + Obsidian |
| `Admin/DanhSachKhuyenMai.cshtml` / `ThemKhuyenMai` / `SuaKhuyenMai` | `_LayoutAdmin` | `.bg-white`, `.table` | Full Light + Obsidian |
| `Admin/DanhSachTaiKhoan.cshtml` / `DanhSachPhanHoi.cshtml` | `_LayoutAdmin` | `.bg-white`, `.table` | Full Light + Obsidian |
| `Admin/InHoaDon.cshtml` | Standalone Print | Clean white invoice print layout | Intentionally Print-Light only |
