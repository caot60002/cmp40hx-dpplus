# CMP 40HX DP++ trên Windows

Chuyển ASUS CMP 40HX sang cấu hình DP++ để dùng cáp DisplayPort → HDMI thụ động ở cổng J1. Công cụ đi kèm kiểm tra và chỉnh dải RGB khi hình bị mất chi tiết ở cả vùng tối và vùng sáng.

**[Tải bản phát hành mới nhất](https://github.com/caot60002/cmp40hx-dpplus/releases/latest)** · [Bản v1.0.0 cho 1F0B](https://github.com/caot60002/cmp40hx-dpplus/releases/tag/v1.0.0)

Giải nén ZIP và chạy `CMP40HX-DPPlus.exe`. Ứng dụng cần Windows 11 x64, .NET Framework 4.8.1 và cấu hình V19 của Cyridd 3.2.0 hoặc 3.2.1. Công cụ dùng V19 có sẵn trong Registry. Bạn có thể dùng giao diện để bật DP++, khôi phục V19 và chỉnh RGB mà không cần Python hoặc Visual Studio.

Bản **v1.1.0** thêm ID **`1F07`** đã swap cho ASUS CMP 40HX. Dùng profile V19 do Cyridd cài cho chính ID này. Người dùng đã xác nhận xuất hình với `1F07` và driver NVIDIA chính thức.

## Luồng hoạt động

```mermaid
flowchart LR
    accTitle: Luồng hoạt động của CMP 40HX DP++
    accDescr: Ba nhánh xử lý gồm cấu hình V19, dải RGB và chẩn đoán Cyridd.

    app["CMP 40HX DP++"]

    app -->|DP++ · GUI / CLI| verify["Kiểm tra card và driver<br/>Bản sao V19 · SHA-256"]
    verify -->|Xem| status["Địa chỉ PCI<br/>và cấu hình hiện tại"]
    verify -->|Đổi cấu hình| save["V19 ↔ V19 DP++<br/>Ghi và đọc lại Registry"]
    save --> boot["Tắt hẳn, bật lại qua<br/>40HX Unlock và thử J1"]

    app -->|RGB · GUI| monitor["NVAPI kiểm tra<br/>màn chính nối với 40HX"]
    monitor --> range["Full 0–255<br/>hoặc Limited 16–235"]

    app -->|Chẩn đoán · GUI| report["Đọc diagnose.txt<br/>và thời điểm lưu"]
    report --> summary["Hiện báo cáo cùng<br/>trạng thái V19 và RGB"]
```

## Cấu hình đã thử

| Thành phần | Kết quả |
| --- | --- |
| Card | ASUS CG161P REV. 2.00, ID `10DE:1F0B`, `SUBSYS_88041043`, REV A1 |
| Phần mềm | Windows 11 x64, driver NVIDIA 621.47, Cyridd 3.2.0, V19, GSP tắt |
| Kết nối | J1 DisplayPort → cáp Ugreen DP sang HDMI → HP P22v G5 |
| Tín hiệu | 1920 × 1080, 59,94 Hz, RGB 8-bit. Windows báo DVI trên đường DP++ này. |
| Dải màu | Với 0–255, các mức 0/16 và 235/255 trùng nhau. Sau khi chuyển sang 16–235, cả hai cặp đều phân biệt được. |

Kết quả trên chỉ áp dụng cho cấu hình đã thử. Các màn hình khác có thể cần RGB Full.

![Windows Advanced display hiển thị HP P22v G5 kết nối với NVIDIA GeForce RTX 2060 SUPER, RGB 8-bit, 1920 × 1080 ở 59,94 Hz](docs/advanced-display.png)

**Kết nối thực tế qua J1.** Windows hiển thị tên GeForce RTX 2060 SUPER theo driver đang dùng. ID PCI `10DE:1F0B` và `SUBSYS_88041043` xác nhận thiết bị là ASUS CMP 40HX. Ảnh cho thấy tín hiệu đang hoạt động ở 59,94 Hz. Mục 74,97 Hz trong danh sách là một lựa chọn khác.

## Chuẩn bị

1. DP++ cần cấu hình **Experimental ASUS video outputs** với V19 cho ID đang chạy. Dùng **Check display setup** của Cyridd để xác nhận trạng thái trước khi bật DP++. Giữ một GPU dự phòng để vào Windows nếu mất hình.
2. Hotfix **v1.2.1** xác minh hai biến thể V19 dựa trên ROM gốc `90.06.67.00.06` và `90.06.67.00.04` từ issue #51. Với biến thể `.04`, dùng Cyridd v3.2.1 và V19 đã tạo từ đúng ROM gốc của card. DP++ đối chiếu SHA-256, ID và dữ liệu backup trước khi ghi. [Ghi chú về biến thể .04](https://github.com/Cyridd/cmpunlocker/issues/51)
3. Kết quả kiểm thử tự động xác nhận chuyển đổi và hoàn tác đúng từng byte. Khả năng xuất hình qua DP → HDMI thụ động trên card `.04` còn cần kiểm thử với màn thật.

## Bật DP++ và hoàn tác

Chạy `CMP40HX-DPPlus.exe` bằng quyền quản trị. Công cụ tìm đúng một card ASUS `1F0B` hoặc `1F07` có `SUBSYS_88041043`, đối chiếu khóa driver và bản sao của Cyridd cho ID đó. `1F07` phải là thiết bị lớp `CC_0302`. Chọn **Bật DP++** hoặc **Khôi phục V19**. Khi chuyển cấu hình, công cụ chỉ ghi giá trị `vbios` của card này.

| Tham số | Thao tác |
| --- | --- |
| `--status` | Xem địa chỉ PCI và V19 hiện tại |
| `--apply` | Ghi V19 DP++ |
| `--restore` | Trả về V19 gốc của Cyridd |

Sau khi đổi cấu hình, tắt hẳn máy, bật lại qua **40HX Unlock** và thử cổng J1. Nếu không có hình, dùng GPU dự phòng để chạy `--restore` và tắt máy, bật lại.

**Trước khi dùng Restore display settings, đổi ID hoặc đổi driver, hãy trả về V19 gốc.** Trong chế độ DP++, trình kiểm tra của Cyridd sẽ báo khác mã băm. [Cách Cyridd 3.2.1 kiểm tra V19](https://github.com/Cyridd/cmpunlocker/blob/v3.2.1/windows/tools/40hxcore/display/profile.go)

## Chỉnh dải RGB

Đặt màn hình nối với 40HX làm màn hình chính. Mở [bảng kiểm tra](Kiem-tra-vung-toi.html) và nhấn F11. Nếu các mức 0 và 16 đều đen, đồng thời 235 và 255 đều trắng, thử **Limited 16–235** trong ứng dụng. Màn hình có thể chớp khi driver đổi dải. Nếu màu bị bạc hoặc đen thành xám, thử lại **Full 0–255**.

Nếu dùng dòng lệnh, [rgb.py](rgb.py) hỗ trợ các thao tác tương ứng với Python 3.9 trở lên. Cả hai công cụ dùng [NVIDIA NVAPI](https://github.com/NVIDIA/nvapi/blob/main/nvapi.h) để kiểm tra card và đầu ra RGB 8-bit.

```powershell
python rgb.py
python rgb.py --limited
python rgb.py --full
```

## Đọc chẩn đoán Cyridd

Từ **v1.2.0**, nút **Xem chẩn đoán Cyridd** hiển thị trạng thái V19 và RGB hiện tại cùng báo cáo `%LOCALAPPDATA%\40HXUnlock\logs\diagnose.txt` nếu có. Báo cáo là dữ liệu Cyridd đã lưu, kèm thời điểm lưu. Các giá trị compute, PCIe và ReBAR trong báo cáo có thể thuộc lần khởi động trước. Bạn có thể chọn văn bản trong cửa sổ để sao chép khi cần hỗ trợ.

## Build từ mã nguồn

Sử dụng Visual Studio 2022 Build Tools có C# 12 và .NET Framework 4.8.1 Developer Pack. Chạy trong PowerShell tại thư mục repo.

```powershell
.\build.ps1
```

Tệp thực thi nằm ở `bin\Release\CMP40HX-DPPlus.exe`. Khi chạy, ứng dụng kiểm tra SHA-256 của V19 đang dùng, áp dụng [bảng thay đổi](dpplus.patch) theo chiều bật hoặc khôi phục, rồi đối chiếu SHA-256 và checksum của 5 phân đoạn trước khi ghi. Hai cấu hình khác nhau đúng 24 byte.

Sau khi build, chạy `.\pack.ps1` để tạo ZIP Windows x64, EXE và tệp SHA-256 trong `bin\dist`. GitHub Actions kiểm tra dữ liệu backup theo ID và hash trước khi đăng artifact ở mỗi PR và mỗi lần cập nhật `main`. Tag phiên bản mới dạng `v1.2.1` tạo một GitHub Release dạng nháp để xem trước rồi phát hành.

Để kiểm tra độc lập với Python 3.9 trở lên, chạy `.\build.ps1 -V19 "D:\VBIOS\V19.bin"` với đường dẫn tệp của bạn. [prepare_images.py](prepare_images.py) sẽ tạo hai tệp tham chiếu trong `obj\profiles`.

## Nguồn

- Mã đọc card và dữ liệu chỉnh DP++ được đối chiếu với CMP40HX One 1.1.1. Bản phát hành chỉ chứa bảng thay đổi, ứng dụng và tài liệu.
- [Cyridd/cmpunlocker v3.2.0](https://github.com/Cyridd/cmpunlocker/tree/v3.2.0) và [cat3399/cmp40hx-display-unlock](https://github.com/cat3399/cmp40hx-display-unlock) cung cấp nền tảng V19 và tài liệu về J1.

## Giấy phép

Dự án sử dụng [giấy phép MIT](LICENSE). [LICENSES.txt](LICENSES.txt) lưu các thông báo bản quyền và giấy phép của Cyridd và cat3399 đi kèm One.
