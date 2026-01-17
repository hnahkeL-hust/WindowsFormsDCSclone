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
    public partial class uc_cd_thongso_gao : UserControl
    {
        public uc_cd_thongso_gao()
        {
            InitializeComponent();
        }

        private void chart1_Click(object sender, EventArgs e)
        {

        }

        private void btnluunoigao_Click(object sender, EventArgs e)
        {
            // --- BƯỚC 1: LẤY DỮ LIỆU TỪ TEXTBOX VÀO BIẾN TOÀN CỤC ---
            try
            {
                Program.kp_gao = float.Parse(txtkpgao.Text);
                Program.ki_gao = float.Parse(txtkigao.Text);
                Program.kd_gao = float.Parse(txtkdgao.Text);
                Program.max_gao = float.Parse(txtmaxgao.Text);
                Program.min_gao = float.Parse(txtmingao.Text);
            }
            catch
            {
                MessageBox.Show("Vui lòng nhập số hợp lệ!", "Lỗi định dạng", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // --- BƯỚC 2: GỬI XUỐNG PLC (NỒI GẠO - OFFSET 0, 4, 8) ---
            if (frm_trangchinh.myPlc != null && frm_trangchinh.myPlc.IsConnected)
            {
                try
                {
                    // Ghi PID Nồi Gạo xuống DB27
                    frm_trangchinh.myPlc.Write("DB27.DBD0", Program.kp_gao);
                    frm_trangchinh.myPlc.Write("DB27.DBD4", Program.ki_gao);
                    frm_trangchinh.myPlc.Write("DB27.DBD8", Program.kd_gao);

                    MessageBox.Show("Đã nạp thông số Gạo xuống PLC thành công!", "Thông báo");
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
                    // Câu lệnh INSERT đầy đủ cho cả 3 nồi để tránh lỗi NULL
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

                    // --- Nồi Gạo (Lấy từ biến Program vừa cập nhật)
                    cmd.Parameters.AddWithValue("@kpG", Program.kp_gao);
                    cmd.Parameters.AddWithValue("@kiG", Program.ki_gao);
                    cmd.Parameters.AddWithValue("@kdG", Program.kd_gao);
                    cmd.Parameters.AddWithValue("@maxG", Program.max_gao);
                    cmd.Parameters.AddWithValue("@minG", Program.min_gao);

                    // --- Nồi Malt (Lấy giá trị cũ từ biến Program)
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

        // Hàm phụ để đỡ phải viết lại đoạn SQL dài dòng
        private void LuuVaoSQL()
        {
            string strConnect = ConfigurationManager.ConnectionStrings["SCADA_Conn"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(strConnect))
            {
                try
                {
                    conn.Open();
                    string sql = @"INSERT INTO PID_ThamSo 
                           (kp_Gao, ki_Gao, kd_Gao, TempMax_Gao, TempMin_Gao,
                            kp_Malt, ki_Malt, kd_Malt, TempMax_Malt, TempMin_Malt,
                            kp_Hoa, ki_Hoa, kd_Hoa, TempMax_Hoa, TempMin_Hoa,
                            NguoiDung, ThoiGian) 
                           VALUES 
                           (@kpG, @kiG, @kdG, @maxG, @minG,
                            @kpM, @kiM, @kdM, @maxM, @minM,
                            @kpH, @kiH, @kdH, @maxH, @minH,
                            @user, GETDATE())";

                    SqlCommand cmd = new SqlCommand(sql, conn);

                    // Nồi Gạo (Lấy giá trị MỚI vừa nhập)
                    cmd.Parameters.AddWithValue("@kpG", Program.kp_gao);
                    cmd.Parameters.AddWithValue("@kiG", Program.ki_gao);
                    cmd.Parameters.AddWithValue("@kdG", Program.kd_gao);
                    cmd.Parameters.AddWithValue("@maxG", Program.max_gao);
                    cmd.Parameters.AddWithValue("@minG", Program.min_gao);

                    // Nồi Malt & Hoa (Lấy giá trị CŨ từ biến Program để không bị NULL)
                    cmd.Parameters.AddWithValue("@kpM", Program.kp_malt);
                    cmd.Parameters.AddWithValue("@kiM", Program.ki_malt);
                    cmd.Parameters.AddWithValue("@kdM", Program.kd_malt);
                    cmd.Parameters.AddWithValue("@maxM", Program.max_malt);
                    cmd.Parameters.AddWithValue("@minM", Program.min_malt);

                    cmd.Parameters.AddWithValue("@kpH", Program.kp_hoa);
                    cmd.Parameters.AddWithValue("@kiH", Program.ki_hoa);
                    cmd.Parameters.AddWithValue("@kdH", Program.kd_hoa);
                    cmd.Parameters.AddWithValue("@maxH", Program.max_hoa);
                    cmd.Parameters.AddWithValue("@minH", Program.min_hoa);

                    cmd.Parameters.AddWithValue("@user", Program.LoaiTaiKhoan);

                    cmd.ExecuteNonQuery();
                }
                catch (Exception ex) { MessageBox.Show("Lỗi lưu SQL: " + ex.Message); }
            }
        }

        private void uc_cd_thongso_gao_Load(object sender, EventArgs e)
        {
            txtkpgao.Text = Program.kp_gao.ToString();
            txtkigao.Text = Program.ki_gao.ToString();
            txtkdgao.Text = Program.kd_gao.ToString();
            txtmaxgao.Text = Program.max_gao.ToString();
            txtmingao.Text = Program.min_gao.ToString();
        }
    }
}
