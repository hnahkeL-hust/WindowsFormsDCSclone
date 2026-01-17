using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace WindowsFormsDCS
{
	public partial class frm_dangnhap : Form
	{
		// 🔹 KẾT NỐI ĐÚNG DATABASE BeerDB
		//private readonly string strConnect =@"Data Source=ADMIN-PC;Initial Catalog=BeerDB;Integrated Security=True";
        string strConnect = ConfigurationManager.ConnectionStrings["SCADA_Conn"].ConnectionString;
        public frm_dangnhap()
		{
			InitializeComponent();
		}

		// 🔹 HÀM LOAD – để khớp với Designer (hết lỗi CS1061)
		private void frm_dangnhap_Load(object sender, EventArgs e)
		{
			// Không cần code gì ở đây
		}

		// 🔹 NÚT ĐĂNG NHẬP
		private void btndangnhap_Click(object sender, EventArgs e)
		{
			if (string.IsNullOrWhiteSpace(txttaikhoan.Text) ||
				string.IsNullOrWhiteSpace(txtmatkhau.Text))
			{
				MessageBox.Show("Vui lòng nhập tài khoản và mật khẩu");
				return;
			}

			try
			{
				using (SqlConnection conn = new SqlConnection(strConnect))
				{
					conn.Open();

					string sql = @"SELECT Role
                                   FROM Users
                                   WHERE Username = @user
                                     AND Password = @pass";

					using (SqlCommand cmd = new SqlCommand(sql, conn))
					{
						cmd.Parameters.AddWithValue("@user", txttaikhoan.Text.Trim());
						cmd.Parameters.AddWithValue("@pass", txtmatkhau.Text.Trim());

						object result = cmd.ExecuteScalar();

						if (result != null)
						{
							// Lưu quyền đăng nhập
							Program.LoaiTaiKhoan = result.ToString();

							MessageBox.Show("Đăng nhập thành công!");

							// Báo cho Program.Main mở form chính
							this.DialogResult = DialogResult.OK;
							this.Close();
						}
						else
						{
							MessageBox.Show("Sai tài khoản hoặc mật khẩu");
						}
					}
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.ToString(), "Lỗi SQL",
								MessageBoxButtons.OK,
								MessageBoxIcon.Error);
			}
		}

		// 🔹 NÚT THOÁT
		private void btnthoat_Click(object sender, EventArgs e)
		{
			Application.Exit();
		}

		// 🔹 HIỂN THỊ / ẨN MẬT KHẨU
		private void checkBox1_CheckedChanged(object sender, EventArgs e)
		{
			txtmatkhau.UseSystemPasswordChar = !checkBox1.Checked;
		}
	}
}
