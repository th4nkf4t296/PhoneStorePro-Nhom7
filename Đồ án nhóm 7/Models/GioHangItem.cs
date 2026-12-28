using System;
using System.Collections.Generic;
using System.Linq;

namespace Đồ_án_nhóm_7.Models
{
    public class GioHangItem
    {
        public int MaSP { get; set; }
        public string TenSP { get; set; }
        public string MaSKU { get; set; }
        public string HinhChinh { get; set; }
        public string TenTH { get; set; }
        public decimal DonGia { get; set; }
        public int SoLuong { get; set; }
        public int SoLuongTon { get; set; }
        public string MauSacChon { get; set; }
        public string DungLuongChon { get; set; }
        public bool DuocChon { get; set; }
        public List<string> DanhSachMau { get; set; }
        public List<string> DanhSachDungLuong { get; set; }

        public GioHangItem()
        {
            DuocChon = true;
            DanhSachMau = new List<string>();
            DanhSachDungLuong = new List<string>();
        }

        public static List<string> BuildDanhSachMau(string mauSacSp, string mauChon = "")
        {
            var list = !string.IsNullOrWhiteSpace(mauSacSp)
                ? mauSacSp.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                          .Select(s => s.Trim())
                          .Where(s => !string.IsNullOrEmpty(s))
                          .Distinct(StringComparer.OrdinalIgnoreCase)
                          .ToList()
                : new List<string>();

            if (!list.Any()) list.Add("Mặc định");

            if (!string.IsNullOrWhiteSpace(mauChon) && !list.Any(m => string.Equals(m, mauChon.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                list.Add(mauChon.Trim());
            }
            return list;
        }

        public static List<string> BuildDanhSachDungLuong(string boNhoSp, string romChon = "")
        {
            var list = new List<string>();
            if (!string.IsNullOrWhiteSpace(boNhoSp))
            {
                foreach (var r in boNhoSp.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var val = r.Trim();
                    if (!string.IsNullOrEmpty(val) && !list.Any(x => string.Equals(x, val, StringComparison.OrdinalIgnoreCase)))
                    {
                        list.Add(val);
                    }
                }
            }

            foreach (var std in new[] { "128 GB", "256 GB", "512 GB", "1 TB" })
            {
                if (!list.Any(x => string.Equals(x, std, StringComparison.OrdinalIgnoreCase)))
                {
                    list.Add(std);
                }
            }

            if (!string.IsNullOrWhiteSpace(romChon) && !list.Any(x => string.Equals(x, romChon.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                list.Add(romChon.Trim());
            }
            return list;
        }

        public GioHangItem(SanPham sp, int soLuong, string mauSac, string dungLuong)
        {
            MaSP = sp.MaSP;
            TenSP = sp.TenSP;
            MaSKU = sp.MaSKU;
            HinhChinh = sp.HinhChinh;
            TenTH = sp.ThuongHieu != null ? sp.ThuongHieu.TenTH : "";
            DonGia = sp.GiaBan;
            SoLuong = soLuong;
            SoLuongTon = sp.SoLuongTon;
            DuocChon = true;

            DanhSachMau = BuildDanhSachMau(sp.MauSac);
            string mauChuan = !string.IsNullOrWhiteSpace(mauSac)
                ? mauSac.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).First().Trim()
                : DanhSachMau.FirstOrDefault() ?? "Mặc định";
            if (mauChuan.Length > 50) mauChuan = mauChuan.Substring(0, 50);

            DanhSachDungLuong = BuildDanhSachDungLuong(sp.BoNhoTrong);
            string romChuan = !string.IsNullOrWhiteSpace(dungLuong)
                ? dungLuong.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).First().Trim()
                : (DanhSachDungLuong.FirstOrDefault() ?? "Tiêu chuẩn");
            if (romChuan.Length > 50) romChuan = romChuan.Substring(0, 50);

            MauSacChon = mauChuan;
            DungLuongChon = romChuan;
            DanhSachMau = BuildDanhSachMau(sp.MauSac, mauChuan);
            DanhSachDungLuong = BuildDanhSachDungLuong(sp.BoNhoTrong, romChuan);
        }

        public string HinhAnh
        {
            get { return HinhChinh; }
            set { HinhChinh = value; }
        }

        public int SoLuongTonKho
        {
            get { return SoLuongTon; }
            set { SoLuongTon = value; }
        }

        public decimal ThanhTien
        {
            get { return DonGia * SoLuong; }
        }
    }

    public class ThongKeDoanhThuThangVM
    {
        public int Nam { get; set; }
        public int Thang { get; set; }
        public int SoDonHang { get; set; }
        public int TongSoDonHang { get; set; }
        public int DonThanhCong { get; set; }
        public int DonDaHuy { get; set; }
        public decimal TongTienHang { get; set; }
        public decimal TongGiamGia { get; set; }
        public decimal DoanhThuThucTe { get; set; }
        public decimal TongGiaTriDatHang { get; set; }
    }

    // Partial class mở rộng cho SanPham (ánh xạ tương thích với các thuộc tính trên View & Controller)
    public partial class SanPham
    {
        private int? _phanTramGiamCustom;

        public string HinhAnh
        {
            get
            {
                if (string.IsNullOrWhiteSpace(HinhChinh)) return "iphone-16-pro-max.png";
                string s = HinhChinh.Trim();
                if (s.StartsWith("uploads/products/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("uploads/products/".Length);
                if (s.StartsWith("~/uploads/products/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("~/uploads/products/".Length);
                if (s.StartsWith("Images/product/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("Images/product/".Length);
                if (s.StartsWith("~/Images/product/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("~/Images/product/".Length);
                if (s.StartsWith("Images/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("Images/".Length);
                if (s.StartsWith("~/Images/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("~/Images/".Length);
                return s;
            }
            set { HinhChinh = value; }
        }

        public string Chipset
        {
            get { return ChipCPU; }
            set { ChipCPU = value; }
        }

        public string Pin
        {
            get { return DungLuongPin; }
            set { DungLuongPin = value; }
        }

        public int PhanTramGiam
        {
            get
            {
                if (_phanTramGiamCustom.HasValue && _phanTramGiamCustom.Value > 0)
                    return _phanTramGiamCustom.Value;
                if (GiaGoc > GiaBan && GiaGoc > 0)
                    return (int)Math.Round((GiaGoc - GiaBan) * 100m / GiaGoc);
                return 0;
            }
            set { _phanTramGiamCustom = value; }
        }

        public decimal DanhGiaTrungBinh
        {
            get { return DiemDanhGia; }
            set { DiemDanhGia = value; }
        }

        public int TongSoDanhGia
        {
            get { return SoLuotDanhGia; }
            set { SoLuotDanhGia = value; }
        }

        public string ChatLieu
        {
            get { return TinhNangNoiBat; }
            set { TinhNangNoiBat = value; }
        }

        public string TrongLuong
        {
            get { return TheSim; }
            set { TheSim = value; }
        }

        public string ChongNuoc
        {
            get { return CongSac; }
            set { CongSac = value; }
        }
    }

    public partial class ThuongHieu
    {
        public string LogoChuan
        {
            get
            {
                if (string.IsNullOrWhiteSpace(HinhLogo)) return "";
                string s = HinhLogo.Trim();
                if (s.StartsWith("uploads/brands/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("uploads/brands/".Length);
                if (s.StartsWith("~/uploads/brands/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("~/uploads/brands/".Length);
                if (s.StartsWith("Images/brand/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("Images/brand/".Length);
                if (s.StartsWith("~/Images/brand/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("~/Images/brand/".Length);
                if (s.StartsWith("Images/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("Images/".Length);
                if (s.StartsWith("~/Images/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("~/Images/".Length);
                return s;
            }
        }
    }

    public partial class HinhAnhSanPham
    {
        public string DuongDanAnh
        {
            get
            {
                if (string.IsNullOrWhiteSpace(DuongDan)) return "iphone-16-pro-max.png";
                string s = DuongDan.Trim();
                if (s.StartsWith("uploads/products/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("uploads/products/".Length);
                if (s.StartsWith("~/uploads/products/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("~/uploads/products/".Length);
                if (s.StartsWith("Images/product/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("Images/product/".Length);
                if (s.StartsWith("~/Images/product/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("~/Images/product/".Length);
                if (s.StartsWith("Images/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("Images/".Length);
                if (s.StartsWith("~/Images/", StringComparison.OrdinalIgnoreCase))
                    return s.Substring("~/Images/".Length);
                return s;
            }
            set { DuongDan = value; }
        }

        public bool LaAnhChinh { get; set; }
    }
}
