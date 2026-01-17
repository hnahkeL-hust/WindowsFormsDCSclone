using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;
using S7.Net;
using System.Configuration;

namespace WindowsFormsDCS
{
    public partial class uc_cd_thongso_hoa : UserControl
    {
        public uc_cd_thongso_hoa()
        {
            InitializeComponent();
        }

        private void uc_cd_thongso_hoa_Load(object sender, EventArgs e)
        {
            txtkphoa.Text = Program.kp_hoa.ToString();
            txtkihoa.Text = Program.ki_hoa.ToString();
            txtkdhoa.Text = Program.kd_hoa.ToString();
            txtmaxhoa.Text = Program.max_hoa.ToString();
            txtminhoa.Text = Program.min_hoa.ToString();
        }

        private void btnluunoihoa_Click(object sender, EventArgs e)
        {
            // --- BƯỚC 1: LẤY DỮ LIỆU TỪ TEXTBOX VÀO BIẾN TOÀN CỤC ---
            try
            {
                // Lưu ý: Chỉ cập nhật biến của Nồi Hoa vì đang ở tab Nồi Hoa
                Program.kp_hoa = float.Parse(txtkphoa.Text);
                Program.ki_hoa = float.Parse(txtkihoa.Text);
                Program.kd_hoa = float.Parse(txtkdhoa.Text);
                Program.max_hoa = float.Parse(txtmaxhoa.Text);
                Program.min_hoa = float.Parse(txtminhoa.Text);
            }
            catch
            {
                MessageBox.Show("Vui lòng nhập số hợp lệ!", "Lỗi định dạng", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // --- BƯỚC 2: GHI XUỐNG PLC (S7-1500) ---
            if (frm_trangchinh.myPlc != null && frm_trangchinh.myPlc.IsConnected)
            {
                try
                {
                    // Ghi PID Nồi Hoa xuống DB27 (Offset 24, 28, 32 - Theo hình TIA Portal)
                    frm_trangchinh.myPlc.Write("DB27.DBD24", Program.kp_hoa);
                    frm_trangchinh.myPlc.Write("DB27.DBD28", Program.ki_hoa);
                    frm_trangchinh.myPlc.Write("DB27.DBD32", Program.kd_hoa);

                    // (Nếu muốn ghi cả Max/Min xuống PLC thì thêm lệnh Write vào đây)

                    MessageBox.Show("Đã nạp xuống PLC thành công!", "Thông báo");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi ghi PLC: " + ex.Message, "Lỗi kết nối");
                }
            }
            else
            {
                MessageBox.Show("Chưa kết nối PLC! Dữ liệu chỉ được lưu vào SQL.", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            // --- BƯỚC 3: LƯU TOÀN BỘ 3 NỒI VÀO SQL (KHẮC PHỤC LỖI NULL) ---
            string strConnect = ConfigurationManager.ConnectionStrings["SCADA_Conn"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(strConnect))
            {
                try
                {
                    conn.Open();
                    // Câu lệnh INSERT đầy đủ cho cả 3 nồi
                    string sql = @"INSERT INTO PID_ThamSo 
                           (
                               kp_Gao, ki_Gao, kd_Gao, TempMax_Gao, TempMin_Gao,
                               kp_Malt, ki_Malt, kd_Malt, TempMax_Malt, TempMin_Malt,
                               kp_Hoa, ki_Hoa, kd_Hoa, TempMax_Hoa, TempMin_Hoa,
                               NguoiDung, ThoiGian
                           ) 
                           VALUES 
                           (
                               @kpG, @kiG, @kdG, @maxG, @minG,
                               @kpM, @kiM, @kdM, @maxM, @minM,
                               @kpH, @kiH, @kdH, @maxH, @minH,
                               @user, GETDATE()
                           )";

                    SqlCommand cmd = new SqlCommand(sql, conn);

                    // --- Nồi Gạo (Lấy từ biến Program - Vì tab này ko có textbox gạo)
                    cmd.Parameters.AddWithValue("@kpG", Program.kp_gao);
                    cmd.Parameters.AddWithValue("@kiG", Program.ki_gao);
                    cmd.Parameters.AddWithValue("@kdG", Program.kd_gao);
                    cmd.Parameters.AddWithValue("@maxG", Program.max_gao);
                    cmd.Parameters.AddWithValue("@minG", Program.min_gao);

                    // --- Nồi Malt (Lấy từ biến Program)
                    cmd.Parameters.AddWithValue("@kpM", Program.kp_malt);
                    cmd.Parameters.AddWithValue("@kiM", Program.ki_malt);
                    cmd.Parameters.AddWithValue("@kdM", Program.kd_malt);
                    cmd.Parameters.AddWithValue("@maxM", Program.max_malt);
                    cmd.Parameters.AddWithValue("@minM", Program.min_malt);

                    // --- Nồi Hoa (Lấy từ biến Program - Vừa được cập nhật ở Bước 1)
                    cmd.Parameters.AddWithValue("@kpH", Program.kp_hoa);
                    cmd.Parameters.AddWithValue("@kiH", Program.ki_hoa);
                    cmd.Parameters.AddWithValue("@kdH", Program.kd_hoa);
                    cmd.Parameters.AddWithValue("@maxH", Program.max_hoa);
                    cmd.Parameters.AddWithValue("@minH", Program.min_hoa);

                    // Người dùng
                    cmd.Parameters.AddWithValue("@user", Program.LoaiTaiKhoan);

                    cmd.ExecuteNonQuery();

                    // Refresh lại bảng lịch sử nếu có
                    // LoadBangPID(); 
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi lưu SQL: " + ex.Message, "Lỗi CSDL");
                }
            }
        }
    }
}
