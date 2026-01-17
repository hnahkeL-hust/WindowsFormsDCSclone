using S7.Net;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsFormsDCS;

enum CheDo { VanHanh, CaiDat, BaoCao }
enum KhuVuc { Gao, Malt, Loc, Hoa, Lang }

namespace WindowsFormsDCS
{
	public partial class frm_trangchinh : Form
	{
        // Khai báo Timer ghi log
        private System.Windows.Forms.Timer tmrGhiLog;

        CheDo cheDoHienTai = CheDo.VanHanh;
		KhuVuc khuVucHienTai = KhuVuc.Gao;

        // 👉 Biến kết nối PLC
        public static Plc myPlc;

        public frm_trangchinh()
		{
			InitializeComponent();
		}
        private void DocVaLuuDuLieu()
        {
            if (myPlc != null && myPlc.IsConnected)
            {
                try
                {
                    // Đọc từ PLC (Nhớ thay địa chỉ offset 100, 200 bằng số thật của bạn)
                    float tGao = ((uint)myPlc.Read("DB28.DBD4")).ConvertToFloat();
                    float tMalt = ((uint)myPlc.Read("DB28.DBD30")).ConvertToFloat();
                    float tHoa = ((uint)myPlc.Read("DB28.DBD56")).ConvertToFloat();

                    // Cập nhật biến hiển thị
                    Program.nhietdonoigao = tGao;
                    Program.nhietdonoimalt = tMalt;
                    Program.nhietdonoihoa = tHoa;

                    // Lưu vào SQL
                    LuuNhietDoVaoSQL(tGao, tMalt, tHoa);
                }
                catch { /* Bỏ qua lỗi để không hiện popup liên tục */ }
            }
        }

        // Hàm phụ để lưu vào SQL cho gọn
        private void LuuNhietDoVaoSQL(float gao, float malt, float hoa)
        {
            try
            {
                string strConnect = ConfigurationManager.ConnectionStrings["SCADA_Conn"].ConnectionString;
                using (SqlConnection conn = new SqlConnection(strConnect))
                {
                    conn.Open();
                    string sql = "INSERT INTO LichSuNhietDo (Temp_Gao, Temp_Malt, Temp_Hoa) VALUES (@gao, @malt, @hoa)";
                    SqlCommand cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@gao", gao);
                    cmd.Parameters.AddWithValue("@malt", malt);
                    cmd.Parameters.AddWithValue("@hoa", hoa);

                    cmd.ExecuteNonQuery();
                }
            }
            catch { } // Chạy ngầm nên có thể bỏ qua lỗi để không hiện popup làm phiền
        }
        private void TmrGhiLog_Tick(object sender, EventArgs e)
        {
            DocVaLuuDuLieu(); // Gọi hàm số 1
        }
        private void frm_trangchinh_FormClosing(object sender, FormClosingEventArgs e)
		{
			DialogResult result = MessageBox.Show(
				"Bạn có chắc chắn muốn thoát chương trình không?",
				"Xác nhận thoát",
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button2);

			if (result == DialogResult.No)
			{
				e.Cancel = true;
			}
		}

		// Hàm này giúp bật/tắt nhanh các nút hàng trên
		private void CauHinhMenuTren(
			bool hiengao, bool hienmalt, bool hienhoa, bool hienloc, bool hienlang)
		{
			btnnoigao.Enabled = hiengao;
			btnnoimalt.Enabled = hienmalt;
			btnnoiloc.Enabled = hienhoa;
			btnnoihoa.Enabled = hienloc;
			btnnoilang.Enabled = hienlang;
		}

		private void btnnoigao_Click(object sender, EventArgs e)
		{
			khuVucHienTai = KhuVuc.Gao;
			CapNhatGiaoDien();
		}

		private void btnnoimalt_Click(object sender, EventArgs e)
		{
			khuVucHienTai = KhuVuc.Malt;
			CapNhatGiaoDien();
		}

		private void btnnoiloc_Click(object sender, EventArgs e)
		{
			khuVucHienTai = KhuVuc.Loc;
			CapNhatGiaoDien();
		}

		private void btnnoihoa_Click(object sender, EventArgs e)
		{
			khuVucHienTai = KhuVuc.Hoa;
			CapNhatGiaoDien();
		}

		private void btnnoilang_Click(object sender, EventArgs e)
		{
			khuVucHienTai = KhuVuc.Lang;
			CapNhatGiaoDien();
		}

		private void btnvanhanh_Click(object sender, EventArgs e)
		{
			cheDoHienTai = CheDo.VanHanh;
			CapNhatGiaoDien();
		}

		private void btncaidat_Click(object sender, EventArgs e)
		{
			cheDoHienTai = CheDo.CaiDat;
			CapNhatGiaoDien();
		}

		private void btnbaocao_Click(object sender, EventArgs e)
		{
			cheDoHienTai = CheDo.BaoCao;
			CapNhatGiaoDien();
		}

		// =========================
		//  PHÂN QUYỀN CHO FORM CHÍNH
		// =========================
		private void ApDungPhanQuyen()
		{
			// Reset trạng thái
			btnvanhanh.Enabled = true;
			btncaidat.Enabled = true;

			// Trường hợp 1: Nếu là OPERATOR
			if (Program.LoaiTaiKhoan == "operator")
			{
				btncaidat.Enabled = false;      // Ẩn/khóa nút Cài đặt
				cheDoHienTai = CheDo.VanHanh;   // Mặc định vô chế độ Vận hành
			}
			// Trường hợp 2: Nếu là ADMIN
			else if (Program.LoaiTaiKhoan == "admin")
			{
				btnvanhanh.Enabled = false;     // Ẩn/khóa nút Vận hành
				cheDoHienTai = CheDo.CaiDat;    // Mặc định vô chế độ Cài đặt
			}
			else
			{
				// Nếu vì lý do gì đó không có quyền -> cho về chế độ Vận hành
				cheDoHienTai = CheDo.VanHanh;
			}
		}

		private void CapNhatGiaoDien()
		{
			UserControl ucCanHienThi = null;

			// 1. Cấu hình menu trên theo chế độ
			switch (cheDoHienTai)
			{
				case CheDo.VanHanh:
					// Yêu cầu: Hiện hết 5 nút
					CauHinhMenuTren(true, true, true, true, true);
					break;

				case CheDo.CaiDat:
					// Yêu cầu: Chỉ hiện 3 nút (Gạo, Malt, Hoa) - Ẩn Lọc, Lắng
					CauHinhMenuTren(true, true, false, true, false);
					break;

				case CheDo.BaoCao:
					// Yêu cầu: Không hiện nút nào
					CauHinhMenuTren(false, false, false, false, false);
					break;
			}

			// 2. Chọn UserControl tương ứng
			switch (cheDoHienTai)
			{
				case CheDo.VanHanh:
					if (khuVucHienTai == KhuVuc.Gao) ucCanHienThi = new uc_vh_gao();
					else if (khuVucHienTai == KhuVuc.Loc) ucCanHienThi = new uc_vh_loc();
					else if (khuVucHienTai == KhuVuc.Hoa) ucCanHienThi = new uc_vh_hoa();
					else if (khuVucHienTai == KhuVuc.Malt) ucCanHienThi = new uc_vh_malt();
					else if (khuVucHienTai == KhuVuc.Lang) ucCanHienThi = new uc_vh_lang();
					break;

				case CheDo.CaiDat:
					if (khuVucHienTai == KhuVuc.Gao) ucCanHienThi = new uc_cd_thongso_gao();
					else if (khuVucHienTai == KhuVuc.Malt) ucCanHienThi = new uc_cd_thongso_malt();
					else if (khuVucHienTai == KhuVuc.Hoa) ucCanHienThi = new uc_cd_thongso_hoa();
					else
					{
						// Lỡ đang ở Nồi Lọc mà bấm sang Cài Đặt (Nồi Lọc bị ẩn) -> Tự nhảy về Nồi Gạo
						khuVucHienTai = KhuVuc.Gao;
						ucCanHienThi = new uc_cd_thongso_gao();
					}
					break;

				case CheDo.BaoCao:
					ucCanHienThi = new uc_bc();
					break;
			}

			// 3. Hiển thị lên Panel
			if (ucCanHienThi != null)
			{
				pnluc.Controls.Clear();
				ucCanHienThi.Dock = DockStyle.Fill;
				pnluc.Controls.Add(ucCanHienThi);
			}
		}

		// =========================
		//   ĐÈN TRẠNG THÁI PLC
		// =========================

		// Bo tròn panel thành hình tròn
		private void MakePanelRound(Panel p)
		{
			int size = Math.Min(p.Width, p.Height);
			using (GraphicsPath gp = new GraphicsPath())
			{
				gp.AddEllipse(0, 0, size - 1, size - 1);
				p.Region = new Region(gp);
			}
		}

		// PLC chưa kết nối: màu xám
		private void SetTrangThaiPLC_Disconnected()
		{
			pnlTrangThaiPLC.BackColor = Color.Gray;
			if (lblTrangThaiPLC != null)
			{
				lblTrangThaiPLC.Text = "PLC: Chưa kết nối";
				lblTrangThaiPLC.ForeColor = Color.Black;
			}
		}

		// PLC đã kết nối: màu xanh
		private void SetTrangThaiPLC_Connected()
		{
			pnlTrangThaiPLC.BackColor = Color.LimeGreen;
			if (lblTrangThaiPLC != null)
			{
				lblTrangThaiPLC.Text = "PLC: Đã kết nối";
				lblTrangThaiPLC.ForeColor = Color.Black;
			}
		}

		private void frm_trangchinh_Load(object sender, EventArgs e)
		{
            
            txtdiachiip.Text = Program.diachiip.ToString();

			// Bo tròn đèn trạng thái PLC
			MakePanelRound(pnlTrangThaiPLC);
			// Trạng thái ban đầu: chưa kết nối
			SetTrangThaiPLC_Disconnected();

			// Áp dụng phân quyền theo loại tài khoản
			ApDungPhanQuyen();

            LoadThamSoTuSQL();
            tmrGhiLog = new System.Windows.Forms.Timer();
            tmrGhiLog.Interval = 120000; // 2 phút (120000 ms)
            tmrGhiLog.Tick += TmrGhiLog_Tick; // Gán sự kiện

            // Load giao diện lần đầu
            CapNhatGiaoDien();
		}

		// Nếu bạn có event Resize cho panel đèn:
		private void pnlTrangThaiPLC_Resize(object sender, EventArgs e)
		{
			MakePanelRound(pnlTrangThaiPLC);
		}

		// =========================
		//   NÚT KẾT NỐI / NGẮT PLC
		// =========================
		private void btnketnoi_Click(object sender, EventArgs e)
		{
            // Nếu CHƯA kết nối -> kết nối
            if (myPlc == null || !myPlc.IsConnected)
            {
                try
                {
                    string ip = txtdiachiip.Text.Trim();
                    if (string.IsNullOrWhiteSpace(ip))
                    {
                        MessageBox.Show("Vui lòng nhập địa chỉ IP của PLC.");
                        return;
                    }

                    // CHỌN LOẠI CPU ĐÚNG VỚI PLC CỦA BẠN
                    // Khởi tạo biến toàn cục myPlc
                    myPlc = new Plc(CpuType.S71500, ip, 0, 1); // rack 0, slot 1
                    myPlc.Open();

                    if (myPlc.IsConnected)
                    {
                        MessageBox.Show("Kết nối PLC thành công!", "PLC",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);

                        btnketnoi.Text = "Ngắt kết nối PLC";
                        SetTrangThaiPLC_Connected();
                        // 1. Kích hoạt Timer đếm 2 phút
                        tmrGhiLog.Start();

                        // 2. Đọc và Lưu ngay lập tức (cho thời điểm 0:00)
                        DocVaLuuDuLieu();

                        // 3. (Tùy chọn) Load tham số PID cũ từ SQL nạp xuống PLC
                        LoadThamSoTuSQL();
                    }
                    else
                    {
                        MessageBox.Show("Không kết nối được PLC!", "PLC",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        SetTrangThaiPLC_Disconnected();
                        tmrGhiLog.Stop(); // Dừng Timer ngay lập tức

                        myPlc.Close();
                        myPlc = null;
                        btnketnoi.Text = "Kết nối PLC";
                        SetTrangThaiPLC_Disconnected();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi kết nối PLC:\n" + ex.Message,
                        "PLC", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    SetTrangThaiPLC_Disconnected();
                }
            }
            // Nếu ĐÃ kết nối -> ngắt
            else
            {
                try
                {
                    myPlc.Close();
                }
                catch { }

                myPlc = null;
                btnketnoi.Text = "Kết nối PLC";
                SetTrangThaiPLC_Disconnected();

                MessageBox.Show("Đã ngắt kết nối PLC.", "PLC",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

		private void label1_Click(object sender, EventArgs e)
		{

		}

		private void pnluc_Paint(object sender, PaintEventArgs e)
		{

		}

		// =========================
		//        ĐĂNG XUẤT
		// =========================
		private void btnDangXuat_Click(object sender, EventArgs e)
		{
			// Hỏi xác nhận
			DialogResult r = MessageBox.Show(
				"Bạn có chắc chắn muốn đăng xuất không?",
				"Đăng xuất",
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2);

			if (r == DialogResult.No)
				return;

			// Xóa thông tin đăng nhập hiện tại
			Program.LoaiTaiKhoan = "";

			// Ẩn form chính
			this.Hide();

			// Mở lại form đăng nhập
			using (frm_dangnhap f = new frm_dangnhap())
			{
				if (f.ShowDialog() == DialogResult.OK)
				{
					// Đăng nhập lại THÀNH CÔNG
					// Áp dụng quyền mới + cập nhật giao diện
					ApDungPhanQuyen();
					CapNhatGiaoDien();

					this.Show();
				}
				else
				{
					// Người dùng bấm Thoát ở màn hình đăng nhập -> thoát hẳn chương trình
					Application.Exit();
				}
			}
		}
        private void LoadThamSoTuSQL()
        {
            try
            {
                string strConnect = ConfigurationManager.ConnectionStrings["SCADA_Conn"].ConnectionString;
                using (SqlConnection conn = new SqlConnection(strConnect))
                {
                    conn.Open();
                    // Lấy 1 dòng dữ liệu mới nhất
                    string sql = "SELECT TOP 1 * FROM PID_ThamSo ORDER BY ThoiGian DESC";

                    SqlCommand cmd = new SqlCommand(sql, conn);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read()) // Nếu tìm thấy dữ liệu
                        {
                            // --- NỒI GẠO ---
                            if (reader["kp_Gao"] != DBNull.Value) Program.kp_gao = Convert.ToSingle(reader["kp_Gao"]);
                            if (reader["ki_Gao"] != DBNull.Value) Program.ki_gao = Convert.ToSingle(reader["ki_Gao"]);
                            if (reader["kd_Gao"] != DBNull.Value) Program.kd_gao = Convert.ToSingle(reader["kd_Gao"]);
                            if (reader["TempMax_Gao"] != DBNull.Value) Program.max_gao = Convert.ToSingle(reader["TempMax_Gao"]);
                            if (reader["TempMin_Gao"] != DBNull.Value) Program.min_gao = Convert.ToSingle(reader["TempMin_Gao"]);

                            // --- NỒI MALT ---
                            if (reader["kp_Malt"] != DBNull.Value) Program.kp_malt = Convert.ToSingle(reader["kp_Malt"]);
                            if (reader["ki_Malt"] != DBNull.Value) Program.ki_malt = Convert.ToSingle(reader["ki_Malt"]);
                            if (reader["kd_Malt"] != DBNull.Value) Program.kd_malt = Convert.ToSingle(reader["kd_Malt"]);
                            if (reader["TempMax_Malt"] != DBNull.Value) Program.max_malt = Convert.ToSingle(reader["TempMax_Malt"]);
                            if (reader["TempMin_Malt"] != DBNull.Value) Program.min_malt = Convert.ToSingle(reader["TempMin_Malt"]);

                            // --- NỒI HOA ---
                            if (reader["kp_Hoa"] != DBNull.Value) Program.kp_hoa = Convert.ToSingle(reader["kp_Hoa"]);
                            if (reader["ki_Hoa"] != DBNull.Value) Program.ki_hoa = Convert.ToSingle(reader["ki_Hoa"]);
                            if (reader["kd_Hoa"] != DBNull.Value) Program.kd_hoa = Convert.ToSingle(reader["kd_Hoa"]);
                            if (reader["TempMax_Hoa"] != DBNull.Value) Program.max_hoa = Convert.ToSingle(reader["TempMax_Hoa"]);
                            if (reader["TempMin_Hoa"] != DBNull.Value) Program.min_hoa = Convert.ToSingle(reader["TempMin_Hoa"]);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Chỉ báo lỗi nếu cần thiết, hoặc có thể bỏ qua để không phiền
                MessageBox.Show("Không tải được dữ liệu cũ từ SQL: " + ex.Message);
            }
        }

        private void frm_trangchinh_Load_1(object sender, EventArgs e)
		{
			// Không dùng tới, bạn có thể bỏ event này trong Properties nếu muốn
		}

        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void pnlTrangThaiPLC_Resize_1(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void pnluc_Paint_1(object sender, PaintEventArgs e)
        {

        }
    }
}
