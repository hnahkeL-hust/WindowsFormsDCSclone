using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using System.Data.SqlClient;
using System.Configuration;
using Excel = Microsoft.Office.Interop.Excel;
 

namespace WindowsFormsDCS
{
    public partial class uc_bc : UserControl
    {
        public uc_bc()
        {
            InitializeComponent();
        }

        private void uc_bc_Load(object sender, EventArgs e)
        {
            VeBieuDo();
            // Cấu hình để chọn Giờ:Phút:Giây (Kiểu 24h)
            dateTimePicker1.Format = DateTimePickerFormat.Custom;
            dateTimePicker1.CustomFormat = "h tt dd/MM/yyyy";
            dateTimePicker1.ShowUpDown = true; // Biến thành nút tăng giảm

            dateTimePicker2.Format = DateTimePickerFormat.Custom;
            dateTimePicker2.CustomFormat = "h tt dd/MM/yyyy";
            dateTimePicker2.ShowUpDown = true; // Biến thành nút tăng giảm
        }
        private void VeBieuDo()
        {
            try
            {
                // 1. Xóa dữ liệu cũ trên biểu đồ (Dùng đúng tên Series tiếng Việt bạn yêu cầu)
                // Lưu ý: Trong phần Design của Chart, bạn phải đặt Name của 3 Series y hệt như dưới đây
                chartnhietdo.Series["Nồi Gạo"].Points.Clear();
                chartnhietdo.Series["Nồi Malt"].Points.Clear();
                chartnhietdo.Series["Nồi Hoa"].Points.Clear();

                // 2. Kết nối SQL
                string strConnect = ConfigurationManager.ConnectionStrings["SCADA_Conn"].ConnectionString;
                using (SqlConnection conn = new SqlConnection(strConnect))
                {
                    conn.Open();
                    // Lấy dữ liệu sắp xếp theo thời gian TĂNG DẦN
                    string sql = "SELECT * FROM LichSuNhietDo ORDER BY ThoiGian ASC";

                    SqlCommand cmd = new SqlCommand(sql, conn);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            // Lấy giá trị từ SQL
                            DateTime time = DateTime.Parse(reader["ThoiGian"].ToString());

                            // Xử lý lỗi nếu dữ liệu bị null (tránh crash phần mềm)
                            float tGao = reader["Temp_Gao"] != DBNull.Value ? float.Parse(reader["Temp_Gao"].ToString()) : 0;
                            float tMalt = reader["Temp_Malt"] != DBNull.Value ? float.Parse(reader["Temp_Malt"].ToString()) : 0;
                            float tHoa = reader["Temp_Hoa"] != DBNull.Value ? float.Parse(reader["Temp_Hoa"].ToString()) : 0;

                            // 3. Vẽ điểm lên biểu đồ (Map đúng cột SQL vào đúng Series)
                            chartnhietdo.Series["Nồi Gạo"].Points.AddXY(time, tGao);
                            chartnhietdo.Series["Nồi Malt"].Points.AddXY(time, tMalt);
                            chartnhietdo.Series["Nồi Hoa"].Points.AddXY(time, tHoa);
                        }
                    }
                }

                // 4. Định dạng trục thời gian
                if (chartnhietdo.ChartAreas.Count > 0)
                {
                    chartnhietdo.ChartAreas[0].AxisX.LabelStyle.Format = "HH:mm:ss";
                    chartnhietdo.ChartAreas[0].AxisX.Title = "Thời Gian";
                    chartnhietdo.ChartAreas[0].AxisY.Title = "Nhiệt Độ (°C)";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi vẽ biểu đồ: " + ex.Message);
            }
        }

        private void chartnhietdo_Click(object sender, EventArgs e)
        {

        }

        private void btnxembaocao_Click(object sender, EventArgs e)
        {

        }
        private void ReleaseObject(object obj)
        {
            try
            {
                System.Runtime.InteropServices.Marshal.ReleaseComObject(obj);
                obj = null;
            }
            catch (Exception ex)
            {
                obj = null;
                MessageBox.Show("Lỗi dọn dẹp bộ nhớ: " + ex.ToString());
            }
            finally
            {
                GC.Collect();
            }
        }
        private void btnxuatexel_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Excel Documents (*.xlsx)|*.xlsx";
            sfd.FileName = "BaoCao_TongHop_" + DateTime.Now.ToString("ddMMyyyy_HHmm") + ".xlsx";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                // Khai báo biến Excel ở ngoài để dễ dọn dẹp ở phần Finally
                Excel.Application xlApp = null;
                Excel.Workbook xlWorkBook = null;
                Excel.Worksheet wsNhietDo = null;
                Excel.Worksheet wsPID = null;

                try
                {
                    MessageBox.Show("Đang tổng hợp dữ liệu 2 bảng... Vui lòng đợi!", "Thông báo");

                    // --- BƯỚC 1: LẤY DỮ LIỆU TỪ SQL ---
                    DataTable dtNhietDo = new DataTable();
                    DataTable dtPID = new DataTable();

                    string strConnect = ConfigurationManager.ConnectionStrings["SCADA_Conn"].ConnectionString;
                    using (SqlConnection conn = new SqlConnection(strConnect))
                    {
                        conn.Open();

                        // 1.1 Lấy bảng Nhiệt Độ
                        string sql1 = "SELECT ThoiGian, Temp_Gao, Temp_Malt, Temp_Hoa FROM LichSuNhietDo ORDER BY ThoiGian DESC";
                        SqlDataAdapter adp1 = new SqlDataAdapter(sql1, conn);
                        adp1.Fill(dtNhietDo);

                        // 1.2 Lấy bảng PID (Lấy hết các cột quan trọng)
                        string sql2 = @"SELECT ThoiGian, NguoiDung, 
                                       kp_Gao, ki_Gao, kd_Gao, 
                                       kp_Malt, ki_Malt, kd_Malt, 
                                       kp_Hoa, ki_Hoa, kd_Hoa 
                                FROM PID_ThamSo ORDER BY ThoiGian DESC";
                        SqlDataAdapter adp2 = new SqlDataAdapter(sql2, conn);
                        adp2.Fill(dtPID);
                    }

                    // --- BƯỚC 2: KHỞI TẠO EXCEL ---
                    xlApp = new Excel.Application();
                    xlWorkBook = xlApp.Workbooks.Add(Type.Missing);

                    // ========================================================
                    // SHEET 1: LỊCH SỬ NHIỆT ĐỘ
                    // ========================================================
                    wsNhietDo = (Excel.Worksheet)xlWorkBook.Worksheets[1]; // Lấy sheet đầu tiên
                    wsNhietDo.Name = "Lịch Sử Nhiệt Độ"; // Đổi tên sheet

                    // Viết Header
                    wsNhietDo.Cells[1, 1] = "Thời Gian";
                    wsNhietDo.Cells[1, 2] = "Nhiệt Độ Gạo";
                    wsNhietDo.Cells[1, 3] = "Nhiệt Độ Malt";
                    wsNhietDo.Cells[1, 4] = "Nhiệt Độ Hoa";
                    wsNhietDo.get_Range("A1", "D1").Font.Bold = true; // In đậm header

                    // Viết Dữ liệu
                    for (int i = 0; i < dtNhietDo.Rows.Count; i++)
                    {
                        // Mẹo: Thêm dấu nháy đơn ' trước thời gian để Excel không tự sửa format
                        wsNhietDo.Cells[i + 2, 1] = "'" + Convert.ToDateTime(dtNhietDo.Rows[i]["ThoiGian"]).ToString("dd/MM/yyyy HH:mm:ss");
                        wsNhietDo.Cells[i + 2, 2] = dtNhietDo.Rows[i]["Temp_Gao"];
                        wsNhietDo.Cells[i + 2, 3] = dtNhietDo.Rows[i]["Temp_Malt"];
                        wsNhietDo.Cells[i + 2, 4] = dtNhietDo.Rows[i]["Temp_Hoa"];
                    }
                    wsNhietDo.Columns.AutoFit(); // Tự căn chỉnh độ rộng cột

                    // ========================================================
                    // SHEET 2: LỊCH SỬ CÀI ĐẶT PID (Thêm mới)
                    // ========================================================
                    wsPID = (Excel.Worksheet)xlWorkBook.Worksheets.Add(); // Tạo thêm sheet mới
                    wsPID.Name = "Lịch Sử PID";

                    // Viết Header (Rất nhiều cột)
                    wsPID.Cells[1, 1] = "Thời Gian Sửa";
                    wsPID.Cells[1, 2] = "Người Sửa";
                    wsPID.Cells[1, 3] = "Kp Gạo"; wsPID.Cells[1, 4] = "Ki Gạo"; wsPID.Cells[1, 5] = "Kd Gạo";
                    wsPID.Cells[1, 6] = "Kp Malt"; wsPID.Cells[1, 7] = "Ki Malt"; wsPID.Cells[1, 8] = "Kd Malt";
                    wsPID.Cells[1, 9] = "Kp Hoa"; wsPID.Cells[1, 10] = "Ki Hoa"; wsPID.Cells[1, 11] = "Kd Hoa";

                    // Tô màu Header cho dễ nhìn (Màu xanh nhạt)
                    Excel.Range headerPID = wsPID.get_Range("A1", "K1");
                    headerPID.Font.Bold = true;
                    headerPID.Interior.Color = System.Drawing.Color.LightCyan;

                    // Viết Dữ liệu PID
                    for (int i = 0; i < dtPID.Rows.Count; i++)
                    {
                        wsPID.Cells[i + 2, 1] = "'" + Convert.ToDateTime(dtPID.Rows[i]["ThoiGian"]).ToString("dd/MM/yyyy HH:mm:ss");
                        wsPID.Cells[i + 2, 2] = dtPID.Rows[i]["NguoiDung"];

                        // Nồi Gạo
                        wsPID.Cells[i + 2, 3] = dtPID.Rows[i]["kp_Gao"];
                        wsPID.Cells[i + 2, 4] = dtPID.Rows[i]["ki_Gao"];
                        wsPID.Cells[i + 2, 5] = dtPID.Rows[i]["kd_Gao"];

                        // Nồi Malt
                        wsPID.Cells[i + 2, 6] = dtPID.Rows[i]["kp_Malt"];
                        wsPID.Cells[i + 2, 7] = dtPID.Rows[i]["ki_Malt"];
                        wsPID.Cells[i + 2, 8] = dtPID.Rows[i]["kd_Malt"];

                        // Nồi Hoa
                        wsPID.Cells[i + 2, 9] = dtPID.Rows[i]["kp_Hoa"];
                        wsPID.Cells[i + 2, 10] = dtPID.Rows[i]["ki_Hoa"];
                        wsPID.Cells[i + 2, 11] = dtPID.Rows[i]["kd_Hoa"];
                    }
                    wsPID.Columns.AutoFit();

                    // --- BƯỚC 3: LƯU VÀ ĐÓNG ---
                    xlWorkBook.SaveAs(sfd.FileName);
                    xlWorkBook.Close(true);
                    xlApp.Quit();

                    MessageBox.Show("Xuất thành công 2 Sheet!\nFile: " + sfd.FileName, "Hoàn tất");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi: " + ex.Message);
                }
                finally
                {
                    // Dọn dẹp bộ nhớ sạch sẽ (Quan trọng)
                    if (wsNhietDo != null) ReleaseObject(wsNhietDo);
                    if (wsPID != null) ReleaseObject(wsPID);
                    if (xlWorkBook != null) ReleaseObject(xlWorkBook);
                    if (xlApp != null) ReleaseObject(xlApp);
                }
            }
        }
    }
}
