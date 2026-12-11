# Changelog

Tất cả thay đổi đáng chú ý của VTC Fast Save được ghi ở đây.
Định dạng theo [Keep a Changelog](https://keepachangelog.com/vi/1.1.0/),
đánh số theo [Semantic Versioning](https://semver.org/lang/vi/).

## [1.6.0] - 2026-12-11

### Changed
- Phím tắt Ctrl+Shift+Q (macOS: Cmd+Shift+Q) chuyển từ `MyTool > Clear Data` sang
  `VTC > Fast Save > Clear Data`, vẫn hỏi lại trước khi xoá. Đang Play thì thoát Play rồi mới xoá, để dữ
  liệu game ghi lúc thoát không quay lại.
- Log xoá save in màu cyan, kèm thông báo trên cửa sổ đang focus.

### Added
- Menu `VTC > Fast Save > Open Save Folder` và `VTC > Fast Save > Inspector`.

## [1.5.0] - 2026-12-02

### Changed
- Auto-property `{ get; set; }` có getter public giờ được lưu như field public (trước đây bị bỏ qua mà
  không báo). `[FastSaveIgnore]` và `[FastSaveInclude]` dùng được trên property.

### Fixed
- Khoảng 1/256 file save định dạng v1 bị nhận nhầm là file v2 và coi là hỏng.
- `SaveAsync` không chạy được trên WebGL (không có thread). Trên WebGL giờ ghi đồng bộ như `Save`.

## [1.4.0] - 2026-12-02

### Added
- `FastSaveLoadStatus.NewerVersion`: file do bản game mới hơn ghi. Dữ liệu bắt đầu trống, file không
  bị sửa và mọi lần `Save`/`SaveAsync` bị chặn cho tới khi cập nhật game hoặc gọi `ClearData()`.

### Fixed
- Mở save bằng bản game cũ hơn không còn coi file là hỏng, không khôi phục `.bak` đè lên file mới.
- `byte[]` lớn hơn khoảng 1 MB đọc lại được; trước đó cả file bị coi là hỏng.
- Collection quá 1.000.000 phần tử bị từ chối lúc ghi thay vì làm hỏng file lúc đọc.
- Một key không ghi được chỉ bị bỏ qua kèm log lỗi; trước đó mọi lần `Save` sau đều ném exception
  và không lưu được gì.

## [1.3.1] - 2026-12-02

### Fixed
- Bộ tự cập nhật lấy git URL từ chính package đã cài thay cho danh sách ghi cứng, nên nhận ra mọi
  package `com.vtcong.*` cài qua GitHub, kể cả package mới như VTC UI.

## [1.3.0] - 2026-12-02

### Added
- `VtcongDependencyInstaller` trong Bootstrap: mỗi lần mở Editor đọc trường `vtcongDependencies`
  trong `package.json` của mọi package `com.vtcong.*` đã cài và tự cài package phụ thuộc còn thiếu
  qua git URL. Bỏ qua package đã nằm sẵn trong `Assets/`.
- Bộ tự cập nhật biết thêm VTC Extensions, VTC Event, VTC FSM và VTC Weighted Randomizer.

## [1.2.2] - 2026-10-27

### Added
- Menu `MyTool > Clear Data` với phím tắt Ctrl+Shift+Q (macOS: Cmd+Shift+Q), cùng chức năng
  `Window > Fast Save Data > Clear Data`.

## [1.2.1] - 2026-10-26

### Fixed
- Bộ tự cập nhật nâng bản cũ bằng git URL không gắn tag. Trước đó URL bị ghim `#v1.1.0` nên nút
  Update của Package Manager chỉ tải lại đúng bản 1.1.0.
- Bộ tự cập nhật không còn nhận nhầm `package.json` cũ trong cache của GitHub ngay sau khi phát hành.

## [1.2.0] - 2026-10-26

### Added
- `FastSaveSettings` trong `Resources` giữ secret riêng của từng game, tạo bằng
  `Window > Fast Save Data > Create Settings`. Save mã hoá bằng secret dùng chung cũ vẫn đọc
  được và được mã hoá lại ở lần Save sau.
- `FastSaveData.LoadStatus` cho biết lần đọc file gần nhất: `NoFile`, `Loaded`,
  `MigratedLegacy`, `RestoredFromBackup` hoặc `Corrupted`.

### Fixed
- Một `SaveAsync` cũ không còn ghi đè bản mới hơn của `Save()` hay `SaveAsync()` gọi sau nó.
- `ClearData()` khi còn `SaveAsync` đang chờ không còn để dữ liệu cũ bị ghi lại.
- `Reload()` không đọc file khi một `SaveAsync` đang ghi dở.
- File save và backup đều hỏng thì bản sao được giữ ở `.corrupt` thay vì bị ghi đè âm thầm.
- Khôi phục từ backup thì file chính được ghi lại ngay, không còn chỉ một bản tốt.

## [1.1.0] - 2026-10-26

### Added
- Tự kiểm tra cập nhật mỗi lần mở Editor cho mọi package `com.vtcong.*` cài qua git URL.
  Bản thấp hơn 1.1.0 được tự nâng lên 1.1.0; bản mới hơn thì hỏi người dùng trước khi cập nhật.

## [1.0.2] - 2026-10-26

### Fixed
- Tạo GUID mới cho toàn bộ file `.meta` của package.
  GUID cũ trùng với bản code gốc, nên ở project đã có sẵn bản đó Unity bỏ qua asset của package
  ("conflicts with ... The asset will be ignored") và các class trong package bị mất.

## [1.0.1] - 2026-09-21

### Fixed
- Chuyển thư mục sample sang `Samples~` và khai báo trong `package.json`.
  Trước đó scene sample nằm thẳng trong package nên Unity từ chối mở với thông báo
  "It is not allowed to open a scene in a read-only package" khi cài qua git URL.
  Giờ import sample qua Package Manager, Unity copy sang `Assets/Samples/` nên mở được.

## [1.0.0] - 2026-09-21

### Added
- Phát hành đầu tiên dưới dạng package UPM độc lập.
