# CMP 40HX DP++ trên Windows

Chuyển ASUS CMP 40HX sang cấu hình DP++ để dùng cáp DisplayPort → HDMI thụ động ở cổng J1. Công cụ đi kèm kiểm tra và chỉnh dải RGB khi hình bị mất chi tiết ở cả vùng tối và vùng sáng.

## Cấu hình đã thử

| Thành phần | Kết quả |
| --- | --- |
| Card | ASUS CG161P REV. 2.00, ID `10DE:1F0B`, `SUBSYS_88041043`, REV A1 |
| Phần mềm | Windows 11 x64, driver NVIDIA 621.47, Cyridd 3.2.0, V19, GSP tắt |
| Kết nối | J1 DisplayPort → cáp Ugreen DP sang HDMI → HP P22v G5 |
| Tín hiệu | 1920 × 1080, 59,94 Hz, RGB 8-bit. Windows báo DVI trên đường DP++ này. |
| Dải màu | Với 0–255, các mức 0/16 và 235/255 trùng nhau. Sau khi chuyển sang 16–235, cả hai cặp đều phân biệt được. |

Kết quả trên chỉ áp dụng cho cấu hình đã thử. Các màn hình khác có thể cần RGB Full.

## Chuẩn bị

1. Dùng [Cyridd 3.2.0](https://github.com/Cyridd/cmpunlocker/releases/tag/v3.2.0) để cài EFI FULL, giữ ID `1F0B` và bật **Experimental ASUS video outputs** với V19. Giữ một GPU dự phòng để vào Windows nếu mất hình.
2. Nếu chưa có `V19.bin`, tạo từ bản sao VBIOS gốc của chính card theo [hướng dẫn Cyridd](https://github.com/Cyridd/cmpunlocker/blob/v3.2.0/windows/README.md#experimental-asus-display-output). Giữ tệp ngoài repo. **Chỉ sử dụng VBIOS qua Registry. Không flash lên chip.**
3. Cài Python 3.9 trở lên, Visual Studio 2022 Build Tools có C# 12 và .NET Framework 4.8.1 Developer Pack.

## Build

Mở PowerShell trong thư mục repo. Thay đường dẫn ví dụ bằng vị trí tệp V19 của bạn.

```powershell
.\build.ps1 -V19 "D:\VBIOS\V19.bin"
```

Build tạo hai tệp trong `obj\profiles` và nhúng chúng vào `bin\Release\CMP40HX-DPPlus.exe`. [prepare_images.py](prepare_images.py) kiểm tra SHA-256 của V19, thêm mục TMDS cho J1, điều chỉnh các thông số truyền tín hiệu và tính lại checksum. Tệp DP++ khác V19 đúng 24 byte. Phần mềm kiểm tra cả 5 phân đoạn và SHA-256 trước khi cho phép sử dụng.

## Bật DP++ và hoàn tác

Chạy `CMP40HX-DPPlus.exe` bằng quyền quản trị. Công cụ tìm đúng một card ASUS `1F0B`, đối chiếu khóa driver và bản sao của Cyridd, rồi hiển thị thao tác tương ứng với cấu hình hiện tại. Chỉ giá trị `vbios` của card này được thay đổi.

| Tham số | Thao tác |
| --- | --- |
| `--status` | Xem địa chỉ PCI, khóa driver và V19 hiện tại |
| `--apply` | Ghi V19 DP++ |
| `--restore` | Trả về V19 gốc của Cyridd |

Sau khi đổi cấu hình, tắt hẳn máy, bật lại qua **40HX Unlock** và thử cổng J1. Nếu không có hình, dùng GPU dự phòng để chạy `--restore` và tắt máy, bật lại.

**Trước khi dùng Restore display settings hoặc đổi driver, hãy trả về V19 gốc.** [Cyridd 3.2.0 kiểm tra SHA-256 của V19](https://github.com/Cyridd/cmpunlocker/blob/v3.2.0/windows/tools/40hxcore/display/profile.go). Trong chế độ DP++, trình kiểm tra của Cyridd sẽ báo khác mã băm.

## Chỉnh dải RGB

Đặt màn hình nối với 40HX làm màn hình chính. [rgb.py](rgb.py) dùng [NVIDIA NVAPI](https://github.com/NVIDIA/nvapi/blob/main/nvapi.h) để kiểm tra card và đầu ra RGB 8-bit. Chạy lệnh đầu tiên để xem trạng thái.

```powershell
python rgb.py
python rgb.py --limited
python rgb.py --full
```

Mở [bảng kiểm tra](Kiem-tra-vung-toi.html) trong trình duyệt và nhấn F11. Nếu các mức 0 và 16 đều đen, đồng thời 235 và 255 đều trắng, thử `--limited`. Màn hình có thể chớp khi driver đổi dải. Chọn dải cho phép phân biệt hai cặp và hiển thị màu tự nhiên nhất. Nếu màu bị bạc hoặc đen thành xám, thử lại `--full`.

## Nguồn

- Mã đọc card và dữ liệu chỉnh DP++ được đối chiếu với CMP40HX One 1.1.1. Hai tệp VBIOS và tệp thực thi được tạo cục bộ khi build.
- [Cyridd/cmpunlocker v3.2.0](https://github.com/Cyridd/cmpunlocker/tree/v3.2.0) và [cat3399/cmp40hx-display-unlock](https://github.com/cat3399/cmp40hx-display-unlock) cung cấp nền tảng V19 và tài liệu về J1.

## Giấy phép

Dự án sử dụng [giấy phép MIT](LICENSE). [LICENSES.txt](LICENSES.txt) lưu các thông báo bản quyền và giấy phép của Cyridd và cat3399 đi kèm One.
