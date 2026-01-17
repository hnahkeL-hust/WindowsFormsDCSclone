using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsDCS
{
    public partial class uc_cd_thongso_malt : UserControl
    {
        public uc_cd_thongso_malt()
        {
            InitializeComponent();
        }

        private void uc_cd_thongso_malt_Load(object sender, EventArgs e)
        {
            txtkpmalt.Text = Program.kp_malt.ToString();
            txtkimalt.Text = Program.ki_malt.ToString();
            txtkdmalt.Text = Program.kd_malt.ToString();
            txtmaxmalt.Text = Program.max_malt.ToString();
            txtminmalt.Text = Program.min_malt.ToString();
        }

        private void btnluunoimalt_Click(object sender, EventArgs e)
        {
            // --- BƯỚC 1: LẤY DỮ LIỆU TỪ TEXTBOX VÀO BIẾN TOÀN CỤC ---
            try
            {
                Program.kp_malt = float.Parse(txtkpmalt.Text);
                Program.ki_malt = float.Parse(txtkimalt.Text);
                Program.kd_malt = float.Parse(txtkdmalt.Text);
                Program.max_malt = float.Parse(txtmaxmalt.Text);
                Program.min_malt = float.Parse(txtminmalt.Text);
            }
            catch
            {
                MessageBox.Show("Vui lòng nhập số hợp lệ!", "Lỗi định dạng", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // --- BƯỚC 2: GỬI XUỐNG PLC (NỒI MALT - OFFSET 12, 16, 20) ---
            if (frm_trangchinh.myPlc != null && frm_trangchinh.myPlc.IsConnected)
            {
                try
                {
                    // Ghi PID Nồi Malt xuống DB27
                    frm_trangchinh.myPlc.Write("DB27.DBD12", Program.kp_malt);
                    frm_trangchinh.myPlc.Write("DB27.DBD16", Program.ki_malt);
                    frm_trangchinh.myPlc.Write("DB27.DBD20", Program.kd_malt);

                    MessageBox.Show("Đã nạp thông số Malt xuống PLC thành công!", "Thông báo");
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

            // --- BƯỚC 3: LƯU TOÀN BỘ 3 NỒI VÀO SQL (ĐẦY ĐỦ NHƯ NỒI HOA) ---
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

                    // --- Nồi Gạo (Lấy giá trị cũ từ biến Program)
                    cmd.Parameters.AddWithValue("@kpG", Program.kp_gao);
                    cmd.Parameters.AddWithValue("@kiG", Program.ki_gao);
                    cmd.Parameters.AddWithValue("@kdG", Program.kd_gao);
                    cmd.Parameters.AddWithValue("@maxG", Program.max_gao);
                    cmd.Parameters.AddWithValue("@minG", Program.min_gao);

                    // --- Nồi Malt (Lấy từ biến Program vừa cập nhật)
                    cmd.Parameters.AddWithValue("@kpM", Program.kp_malt);
                    cmd.Parameters.AddWithValue("@kiM", Program.ki_malt);
                    cmd.Parameters.AddWithValue("@kdM", Program.kd_malt);
                    cmd.Parameters.AddWithValue("@maxM", Program.max_malt);
                    cmd.Parameters.AddWithValue("@minM", Program.min_malt);

                    // --- Nồi Hoa (Lấy giá trị cũ từ biến Program)
                    cmd.Parameters.AddWithValue("@kpH", Program.kp_hoa);
                    cmd.Parameters.AddWithValue("@kiH", Program.ki_hoa);
                    cmd.Parameters.AddWithValue("@kdH", Program.kd_hoa);
                    cmd.Parameters.AddWithValue("@maxH", Program.max_hoa);
                    cmd.Parameters.AddWithValue("@minH", Program.min_hoa);

                    // Người dùng
                    cmd.Parameters.AddWithValue("@user", Program.LoaiTaiKhoan);

                    cmd.ExecuteNonQuery();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi lưu SQL: " + ex.Message, "Lỗi CSDL");
                }
            }
        }
    }
}
