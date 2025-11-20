using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SWEP_CarRentalSystem.Models;

namespace SWEP_CarRentalSystem.Helpers
{
    public class PdfService
    {
        public byte[] GenerateContractPdf(RentalContract contract, Customer customer)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(11));
                    page.Header().Column(col =>
                    {
                        col.Item().AlignCenter().Text("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM")
                            .Bold().FontSize(12);

                        col.Item().AlignCenter().Text("Độc lập - Tự do - Hạnh phúc")
                            .FontSize(12);

                        col.Item().AlignCenter().Text("----------------")
                            .FontSize(10);

                        col.Item().PaddingTop(10).AlignCenter()
                            .Text("HỢP ĐỒNG THUÊ XE TỰ LÁI")
                            .Bold().FontSize(20).FontColor(Colors.Red.Medium);

                        col.Item().AlignCenter().Text($"Số: {contract.ContractNumber}").Italic();

                        col.Item().PaddingTop(20);
                    });
                    page.Content().Column(col =>
                    {
                        col.Item().Text($"Hôm nay, ngày {DateTime.Now.Day} tháng {DateTime.Now.Month} năm {DateTime.Now.Year}, tại văn phòng công ty, chúng tôi gồm:");
                        col.Item().PaddingBottom(10);

                        // Bên A
                        col.Item().Text("BÊN A: CÔNG TY CHO THUÊ XE SWEP - CAR RENTAL (BÊN CHO THUÊ)")
                            .Bold();

                        col.Item().PaddingLeft(15).Column(c =>
                        {
                            c.Item().Text("Đại diện: Ông Nguyễn Văn Admin - Chức vụ: Giám đốc");
                            c.Item().Text("Địa chỉ: 123 Đường ABC, Quận 1, TP.HCM");
                            c.Item().Text("Điện thoại: 1900 1234");
                        });

                        col.Item().PaddingBottom(10);

                        // Bên B
                        col.Item().Text("BÊN B: KHÁCH HÀNG (BÊN THUÊ)").Bold();

                        col.Item().PaddingLeft(15).Column(c =>
                        {
                            c.Item().Text($"Ông/Bà: {customer.FullName}");
                            c.Item().Text($"CMND/CCCD: {customer.IdNumber ?? "...................."}");
                            c.Item().Text($"Điện thoại: {customer.Phone}");
                            c.Item().Text($"Địa chỉ: {customer.Address ?? "..................................................."}");
                        });

                        col.Item().PaddingBottom(15);

                        col.Item().Text("Hai bên cùng thống nhất ký kết hợp đồng thuê xe với các điều khoản sau:")
                            .Italic();

                        col.Item().PaddingBottom(10);
                        col.Item().Text("ĐIỀU 1: ĐỐI TƯỢNG HỢP ĐỒNG").Bold();

                        col.Item().PaddingTop(5).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(30);
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(CellStyle).Text("STT");
                                header.Cell().Element(CellStyle).Text("Loại xe");
                                header.Cell().Element(CellStyle).Text("Biển số");
                                header.Cell().Element(CellStyle).Text("Giá thuê/ngày");
                            });

                            int i = 1;
                            foreach (var detail in contract.ContractDetails)
                            {
                                table.Cell().Element(CellStyle).Text(i++.ToString());
                                table.Cell().Element(CellStyle).Text(detail.Vehicle?.VehicleType?.Name ?? "Xe ô tô");
                                table.Cell().Element(CellStyle).Text(detail.Vehicle?.LicensePlate ?? "Đang cập nhật");
                                table.Cell().Element(CellStyle).Text($"{detail.PricePerDay:N0} VND");
                            }

                            static IContainer CellStyle(IContainer container)
                            {
                                return container.Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
                            }
                        });

                        col.Item().PaddingBottom(10);
                        col.Item().Text("ĐIỀU 2: THỜI GIAN VÀ GIÁ TRỊ HỢP ĐỒNG").Bold();
                        col.Item().PaddingLeft(15).Column(c =>
                        {
                            c.Item().Text($"- Thời gian nhận xe: {contract.StartDate:HH:mm dd/MM/yyyy}");
                            c.Item().Text($"- Thời gian trả xe: {contract.EndDate:HH:mm dd/MM/yyyy}");
                            c.Item().Text($"- Địa điểm giao xe: {contract.PickupLocation}");
                            c.Item().Text($"- Tổng giá trị hợp đồng: {contract.TotalAmount:N0} VND");
                            c.Item().Text($"- Đặt cọc (50%): {contract.DepositAmount:N0} VND (Đã thanh toán)");
                            c.Item().Text($"- Còn lại phải thanh toán: {(contract.TotalAmount - contract.DepositAmount):N0} VND");
                        });

                        col.Item().PaddingBottom(10);

                        // Điều 3
                        col.Item().Text("ĐIỀU 3: TRÁCH NHIỆM CỦA CÁC BÊN").Bold();
                        col.Item().PaddingLeft(15).Text("- Bên B cam kết sử dụng xe đúng mục đích, không sử dụng vào mục đích phi pháp.");
                        col.Item().PaddingLeft(15).Text("- Bên B chịu trách nhiệm về vi phạm giao thông trong thời gian thuê.");
                        col.Item().PaddingLeft(15).Text("- Bên A đảm bảo xe hoạt động tốt, đầy đủ giấy tờ khi giao xe.");
                    });

                    page.Footer().PaddingTop(30).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().AlignCenter().Text("ĐẠI DIỆN BÊN A").Bold();
                            c.Item().AlignCenter().Text("(Ký, đóng dấu)");
                            c.Item().Height(60);
                        });

                        row.RelativeItem().Column(c =>
                        {
                            c.Item().AlignCenter().Text("ĐẠI DIỆN BÊN B").Bold();
                            c.Item().AlignCenter().Text("(Ký, ghi rõ họ tên)");
                            c.Item().Height(60);
                            c.Item().AlignCenter().Text(customer.FullName);
                        });
                    });
                });
            });

            return document.GeneratePdf();
        }
        public byte[] GenerateRevenueReportPdf(List<Payment> payments, DateTime fromDate, DateTime toDate)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(11));

                    page.Header().Column(col =>
                    {
                        col.Item().Text("CÔNG TY CHO THUÊ XE SWEP").Bold().FontSize(14);
                        col.Item().Text("Địa chỉ: 123 Đường ABC, TP.HCM").FontSize(10);
                        col.Item().PaddingTop(20).AlignCenter().Text("BÁO CÁO DOANH THU").Bold().FontSize(20).FontColor(Colors.Blue.Medium);
                        col.Item().AlignCenter().Text($"Từ ngày {fromDate:dd/MM/yyyy} đến ngày {toDate:dd/MM/yyyy}").Italic();
                        col.Item().PaddingTop(20);
                    });

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(30);
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });
                        table.Header(header =>
                        {
                            header.Cell().Element(CellStyle).Text("STT").Bold();
                            header.Cell().Element(CellStyle).Text("Ngày thu").Bold();
                            header.Cell().Element(CellStyle).Text("Hợp đồng").Bold();
                            header.Cell().Element(CellStyle).Text("Loại thu").Bold();
                            header.Cell().Element(CellStyle).AlignRight().Text("Số tiền (VND)").Bold();
                        });
                        int i = 1;
                        decimal totalAmount = 0;

                        foreach (var payment in payments)
                        {
                            table.Cell().Element(CellStyle).Text(i++.ToString());
                            table.Cell().Element(CellStyle).Text(payment.PaymentDate.ToString("dd/MM/yyyy HH:mm"));
                            table.Cell().Element(CellStyle).Text(payment.RentalContract?.ContractNumber ?? "N/A");
                            table.Cell().Element(CellStyle).Text(payment.PaymentType == "Deposit" ? "Đặt cọc" : "Thanh toán cuối");
                            table.Cell().Element(CellStyle).AlignRight().Text($"{payment.Amount:N0}");

                            totalAmount += payment.Amount;
                        }
                        table.Footer(footer =>
                        {
                            footer.Cell().ColumnSpan(4).Element(CellStyle).AlignRight().Text("TỔNG CỘNG:").Bold().FontSize(12);
                            footer.Cell().Element(CellStyle).AlignRight().Text($"{totalAmount:N0}").Bold().FontSize(12).FontColor(Colors.Red.Medium);
                        });

                        static IContainer CellStyle(IContainer container)
                        {
                            return container.Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
                        }
                    });

                    page.Footer().PaddingTop(20).AlignCenter().Text(x =>
                    {
                        x.Span("Người lập báo cáo: Admin  |  Ngày xuất: ");
                        x.Span(DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                    });
                });
            });

            return document.GeneratePdf();
        }
    }
}
