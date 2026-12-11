# VTC FastSave

Save game nhị phân cho Unity: nhanh, file gọn, hỗ trợ đa dạng kiểu dữ liệu và class tự định nghĩa.

## Cài đặt

Unity ▸ **Window ▸ Package Manager ▸ + ▸ Add package from git URL**:

```
https://github.com/vtcong2299/VTC_FastSaveData.git
```

Không phụ thuộc package nào khác. Odin là tuỳ chọn — chỉ ảnh hưởng phần Example.

## Cập nhật

Mỗi lần mở Unity Editor, package kiểm tra tất cả các package `com.vtcong.*` đang cài qua git URL:

- Bản thấp hơn 1.1.0 được tự nâng lên bản mới nhất, không cần thao tác.
- Có bản mới hơn trên GitHub thì hiện hộp thoại: **Cập nhật**, **Để sau** (hỏi lại lần mở sau) hoặc **Bỏ qua bản này**.
- Cài bằng git URL **không gắn tag** (`...git`, không phải `...git#v1.1.0`). URL có tag thì nút
  **Update** của Package Manager chỉ tải lại đúng tag đó. Project đang ghim tag sẽ được bỏ tag khi
  bấm **Cập nhật** trong hộp thoại trên.

Không chạy trong batchmode (CI). Mất mạng thì bỏ qua, không báo lỗi.

## Dùng nhanh

```csharp
FastSaveData.SetInt("coin", 1000);
FastSaveData.SetVector3("checkpoint", transform.position);
FastSaveData.SetList("unlocked", new List<string> { "map1", "map2" });
FastSaveData.SetClass("player", profile);
FastSaveData.Save();

var coin = FastSaveData.GetInt("coin");
var profile = FastSaveData.GetClass<PlayerProfile>("player");
```

Không cần gọi `Save()` khi thoát game: package tự lưu ở `OnApplicationQuit`,
`OnApplicationPause(true)` và khi mất focus. Tắt bằng `FastSaveData.AutoSave = false`.

## Trước khi build

Tạo secret riêng cho game: **Window ▸ Fast Save Data ▸ Create Settings**. Lệnh này tạo
`Assets/Resources/FastSaveSettings.asset` với một secret ngẫu nhiên.

- Chưa có settings thì package dùng secret dùng chung như bản 1.1.0 trở về trước, và
  Editor hiện cảnh báo. Repo package là public nên secret đó ai cũng biết.
- Save đã mã hoá bằng secret dùng chung vẫn đọc được, và được mã hoá lại bằng secret
  của game ở lần Save sau (`LoadStatus == MigratedLegacy`).
- **Không đổi secret sau khi đã phát hành.** Save của người chơi sẽ không đọc được nữa.

## Kiểu hỗ trợ

| Nhóm | Kiểu |
|---|---|
| Số | `bool` `byte` `sbyte` `short` `ushort` `int` `uint` `long` `ulong` `float` `double` `decimal` `char` |
| Chuỗi / định danh | `string` `Guid` |
| Thời gian | `DateTime` (giữ `Kind`) `TimeSpan` `DateTimeOffset` |
| Unity | `Vector2/3/4` `Vector2Int` `Vector3Int` `Quaternion` `Color` `Color32` `Rect` `Bounds` |
| Enum | mọi enum, kể cả `[Flags]` |
| Collection | `List<T>` `T[]` `Dictionary<K,V>` `byte[]`, lồng nhau tuỳ ý |
| Class / struct | bất kỳ kiểu có constructor không tham số |

Không lưu được (bị chặn ngay tại `Set` kèm thông báo rõ): `UnityEngine.Object`,
delegate, con trỏ, `HashSet`/`Queue`/`Stack` (chuyển sang `List<T>`).

Mỗi collection tối đa 1.000.000 phần tử; `byte[]` không bị giới hạn này. Key nào không ghi được
lúc `Save` (ví dụ collection quá lớn) bị bỏ qua và Console báo
`Không ghi được key '...'`; các key còn lại vẫn được lưu bình thường.

## Lưu class

Mặc định dùng reflection, quy ước giống Unity:

```csharp
public class PlayerProfile
{
    public int Level;                              // lưu
    [SerializeField] private int _score;           // lưu
    private int _temp;                             // bỏ qua
    [FastSaveIgnore] public float RuntimeCache;    // bỏ qua
    [FastSaveInclude] private int _forced;         // lưu
    public int Gold { get; private set; }          // lưu (auto-property có getter public)
    [FastSaveIgnore] public int Combo { get; set; } // bỏ qua
}
```

Mỗi field được ghi kèm hash tên, nên **thêm, xoá hoặc đổi thứ tự field vẫn đọc được
save cũ** (field mới nhận giá trị mặc định, field đã xoá bị bỏ qua).

Với class được lưu rất nhiều, implement `IFastSaveSerializable` để bỏ qua reflection
và không ghi tên field:

```csharp
public class CompactStats : IFastSaveSerializable
{
    public int Kills;
    public string Map;

    public void FastSaveWrite(FastSaveWriter w) { w.WriteInt(Kills); w.WriteString(Map); }
    public void FastSaveRead(FastSaveReader r)  { Kills = r.ReadInt(); Map = r.ReadString(); }
}
```

## Lưu ý về reference type

`Get<T>` trả về chính object đang nằm trong bộ nhớ. Nếu bạn sửa nó mà không gọi `Set`
lại, hãy gọi `FastSaveData.MarkDirty()`. Auto-save lúc thoát game sẽ tự ghi cưỡng bức
khi có entry reference type nên trường hợp này vẫn an toàn.

## API chính

| | |
|---|---|
| `Set<T>` / `Get<T>` | tổng quát cho mọi kiểu |
| `SetInt/Float/Bool/String/Vector3/Color/DateTime/Enum/Bytes/...` | tiện dụng |
| `SetList/GetList`, `SetArray/GetArray`, `SetDictionary/GetDictionary` | collection |
| `SetClass/GetClass` | class |
| `Save(force)` | ghi đồng bộ, trả về là dữ liệu đã nằm trên đĩa |
| `SaveAsync(force)` | serialize ở main thread, ghi file ở background thread |
| `WaitForPendingWrites(ms)` | chờ mọi `SaveAsync` đang bay ghi xong |
| `HasPendingWrites` | còn `SaveAsync` chưa ghi xong hay không |
| `Reload()` | đọc lại từ đĩa |
| `LoadStatus` | kết quả lần đọc file gần nhất, xem mục File hỏng |
| `HasKey` `DeleteKey` `ClearData` `GetAllKeys` `GetValueType` `MarkDirty` | quản lý |
| `Encryption` `AutoSave` `AutoSaveInterval` | cấu hình |
| `OnBeforeSave` `OnAfterSave` `OnAfterLoad` | sự kiện |

### Save hay SaveAsync

Đo trên Windows/NVMe: ghi đĩa chiếm hơn 90% chi phí của `Save()`, còn serialize +
mã hoá chỉ 0.2–0.9 ms. `SaveAsync()` giữ phần serialize trên thread gọi rồi đẩy phần
ghi đĩa sang background.

| | `Save()` | `SaveAsync()` |
|---|---|---|
| Main thread bị khoá (44 field) | 3.05 ms | **0.22 ms** |
| Main thread bị khoá (5000 entry) | 7.73 ms | **0.84 ms** |
| Trả về = chắc chắn đã trên đĩa | **có** | không |

Dùng `SaveAsync()` trong lúc chơi; dùng `Save()` lúc thoát game và trước những thao tác
cần chắc chắn (IAP, gọi server). Auto-save đã làm đúng như vậy sẵn.

`OnAfterSave` luôn bắn **trên main thread** sau khi dữ liệu thật sự nằm trên đĩa, với
cả hai hàm — nên dùng được API Unity bên trong callback.

Bị kill giữa lúc `SaveAsync` đang ghi thì **không hỏng file**: file tạm chưa được
`File.Replace` nên file chính vẫn là bản cũ nguyên vẹn. Và auto-save lúc thoát game
kiểm tra `HasPendingWrites` nên sẽ ghi lại đồng bộ, không bỏ sót lần lưu cuối.

Mỗi lần pack được đánh số. Trên đĩa luôn là bản mới nhất: một `SaveAsync` cũ tới lượt
ghi sau một lần `Save()` hoặc `SaveAsync()` mới hơn thì bị bỏ qua, và `ClearData()`
huỷ mọi `SaveAsync` đang chờ.

### Nên lưu thế nào

Mỗi lần lưu ghi lại **toàn bộ** file, không chỉ key vừa đổi. Vì vậy chi phí phụ thuộc
vào số lần lưu và tổng dung lượng save, không phụ thuộc số lần gọi `Set`.

**Chọn hàm theo tình huống:**

| Tình huống | Gọi | Vì sao |
|---|---|---|
| Qua màn, nhận thưởng, đổi trang bị, mở khoá | `SaveAsync()` | main thread chỉ tốn phần serialize, không khựng frame |
| Mua IAP xong, trước khi gửi dữ liệu lên server, trước thao tác không làm lại được | `Save()` | hàm trả về là dữ liệu đã nằm trên đĩa |
| Người chơi bấm Home, tắt app, chuyển app | không cần gọi | auto-save gọi `Save()` ở pause, mất focus và quit |
| Đổi giá trị liên tục (vị trí, thời gian chơi, máu) | chỉ `Set`, để `AutoSaveInterval` lưu | không lưu theo frame |
| Game chạy lâu không có mốc rõ ràng (idle, sandbox) | `AutoSaveInterval = 30` đến `60` | lưới an toàn bằng `SaveAsync`, giới hạn dữ liệu mất khi crash |

**Để lưu nhanh hơn:**

- Gọi nhiều `Set` rồi lưu **một lần**. Mười lần `Set` rồi một `SaveAsync()` rẻ hơn
  nhiều so với mười lần lưu.
- Không gọi `Save()` trong `Update`, `OnDestroy` của nhiều object hay trong vòng lặp.
  Không có thay đổi thì `Save()` và `SaveAsync()` tự bỏ qua, nhưng `force: true` thì
  luôn ghi.
- Giữ file save nhỏ: không lưu dữ liệu tính lại được (config, cache, dữ liệu từ server).
  Class lưu nhiều lần hoặc có nhiều phần tử thì implement `IFastSaveSerializable`.
- `Obfuscate` (mặc định) đủ nhanh cho mọi lần lưu. `Aes` chậm hơn, chỉ dùng khi thật cần.
- Không gọi `WaitForPendingWrites()` trên main thread trong lúc chơi. Hàm này chặn tới
  khi ghi xong, mất hết lợi ích của `SaveAsync()`.

**Để đỡ mất dữ liệu:**

- Sửa trực tiếp object lấy từ `Get<T>` (list, dictionary, class) thì phải gọi
  `MarkDirty()` hoặc `Set` lại. Auto-save lúc pause và quit vẫn ghi, nhưng
  `AutoSaveInterval` và `SaveAsync()` không ép ghi sẽ **bỏ qua** vì không thấy thay đổi.
  ```csharp
  var inventory = FastSaveData.GetList<string>("inventory");
  inventory.Add("sword");
  FastSaveData.MarkDirty();
  FastSaveData.SaveAsync();
  ```
- Lưu ngay sau mốc quan trọng, không đợi tới lúc thoát. Trên mobile hệ điều hành có thể
  kill app mà không gọi `OnApplicationQuit`.
- Cả hai hàm không ném exception khi ghi lỗi (đầy bộ nhớ, không có quyền ghi): lỗi được
  log và dữ liệu được đánh dấu chưa lưu để lần sau ghi lại. Với thao tác quan trọng, kiểm
  tra ngay sau `Save()`:
  ```csharp
  FastSaveData.SetInt("gem", gem + purchased);
  FastSaveData.Save();
  if (FastSaveData.IsDirty) ShowSaveError();
  ```
  Với `SaveAsync()`, `OnAfterSave` chỉ bắn khi ghi thành công.
- Gọi `Save()` và `SaveAsync()` xen kẽ, nhiều lần liên tiếp đều an toàn: trên đĩa luôn
  là bản mới nhất.
- Kiểm tra `LoadStatus` trong `OnAfterLoad` để biết khi nào save bị hỏng (xem mục File hỏng).
- Không tắt `AutoSave` nếu game không tự lưu ở pause và quit.

## File hỏng

`FastSaveData.LoadStatus` cho biết lần đọc file gần nhất ra sao. Kiểm tra trong
`OnAfterLoad`:

| Giá trị | Nghĩa |
|---|---|
| `NoFile` | chưa có file save |
| `Loaded` | đọc file chính thành công |
| `MigratedLegacy` | file dùng secret dùng chung cũ, lần Save sau mã hoá lại |
| `RestoredFromBackup` | file chính hỏng, đã khôi phục từ `.bak` và ghi lại file chính |
| `Corrupted` | file chính và `.bak` đều hỏng, dữ liệu bắt đầu trống |
| `NewerVersion` | file do bản game mới hơn ghi, dữ liệu bắt đầu trống và mọi lần `Save` bị chặn |

Khi gặp `NewerVersion`, báo người chơi cập nhật game. File không bị sửa hay xoá, nên sau khi
cập nhật save vẫn còn nguyên. `ClearData()` bỏ chặn và xoá save.

Package không bao giờ xoá file hỏng: trước khi ghi đè, bản sao được giữ ở
`FastSaveData.dat.corrupt` (và `.bak.corrupt`) cạnh file save. Khi gặp `Corrupted`,
game có thể báo người chơi, kéo cloud save về, hoặc gửi file `.corrupt` để cứu dữ liệu.

## Mã hoá

`FastSaveData.Encryption`:

- `None` — nhanh nhất, dùng khi debug.
- `Obfuscate` (mặc định) — keystream xorshift128 seed bằng SHA256(secret) + checksum.
  Chặn sửa file bằng hex editor. **Không** chống được người biết reverse binary.
- `Aes` — AES-256-CBC, IV ngẫu nhiên mỗi lần lưu.

Dữ liệu thật sự quan trọng (tiền tệ trả phí, xếp hạng) vẫn phải xác thực phía server.

## Editor

`Window > Fast Save Data`:

- **Inspector** — xem key, kiểu, giá trị, dung lượng; xoá từng key.
- **Open Example Scene** — mở scene test (chỉ có sau khi import sample).
- **Open Save Folder** — mở thư mục `persistentDataPath`.
- **Clear Data** — xoá toàn bộ save, hỏi lại trước khi xoá.
- **Create Settings** — tạo `FastSaveSettings` với secret ngẫu nhiên, hoặc chọn asset đã có.

`VTC > Fast Save`: **Clear Data** với phím tắt **Ctrl+Shift+Q** (macOS: **Cmd+Shift+Q**), cũng hỏi lại trước khi
xoá. Đang Play thì tool thoát Play trước rồi mới xoá, để game không ghi lại dữ liệu cũ lúc thoát. Xoá xong
Console in dòng màu cyan `[FastSaveData] Đã xoá save data.` Cùng menu có **Open Save Folder** và **Inspector**.

## Example

Import sample **Example** qua Package Manager (xem mục cuối), rồi mở
`Window ▸ Fast Save Data ▸ Open Example Scene`. Scene có sẵn GameObject
**FastSave Example**.

Menu đó nằm trong sample nên chỉ xuất hiện sau khi import.

### Schema nằm trong ScriptableObject

`FastSaveExampleData` khai báo **44 field** phủ mọi kiểu FastSave hỗ trợ. Mỗi field
public trong đó là một key trong file save (`"example." + tên field`).

Randomize, Save và Load đều duyệt đúng danh sách field này bằng reflection, nên
**thêm một field mới vào ScriptableObject là nó tự động được random, lưu và đọc lại** —
không phải sửa thêm dòng code nào:

```csharp
public class FastSaveExampleData : SerializedScriptableObject
{
    public int intValue;
    public Dictionary<string, int> resources;
    public PlayerProfile profile;
    public List<InventoryItem> inventory;
    // thêm field ở đây là xong
}
```

`FastSaveRandom` sinh giá trị ngẫu nhiên cho bất kỳ kiểu nào FastSave lưu được, kể cả
class lồng nhau, và tôn trọng đúng quy ước field của FastSave (`[FastSaveIgnore]` bị bỏ
qua, `[SerializeField] private` được tính) nên bước Verify mới so được chính xác.
Gọi `FastSaveRandom.Seed(123)` nếu muốn sinh lại đúng bộ dữ liệu cũ khi debug.

### Nút bấm

Có ở hai chỗ: Inspector (Odin, hoặc inspector dự phòng nếu chưa cài Odin) và bảng GUI
trên màn hình khi Play — bảng GUI để test được cả trên máy thật.

| Nút | Việc |
|---|---|
| 1. Randomize Data | random mọi field khai báo trong asset |
| 2. Save | đẩy từng field thành một key rồi ghi xuống đĩa |
| 3. Reset & Load | xoá trắng asset, đọc lại từ đĩa — dữ liệu phải hiện lại đủ |
| 4. Verify Round Trip | làm tự động cả 3 bước trên rồi so từng field, báo PASS/FAIL |
| Save Async / Clear Save | ghi ở background thread, xoá file save |
| Validate Schema | kiểm tra mọi field khai báo có lưu được không |
| Benchmark / Dump / Test Unsupported | đo hiệu năng, in toàn bộ entry, thử kiểu bị chặn |

**Test auto-save:** bấm *1. Randomize Data*, thoát Play mode mà **không** bấm Save,
Play lại rồi bấm *3. Reset & Load* — dữ liệu phải còn nguyên.

> Không cài Odin thì asset vẫn chạy đúng lúc runtime, nhưng Unity không lưu được
> `Dictionary`/`DateTime`/`Guid`/`decimal` vào file `.asset`, nên những field đó sẽ về
> mặc định sau khi reload editor. Có Odin (`SerializedScriptableObject`) thì lưu đủ.

## Format

File v2. Số nguyên dùng varint zig-zag, mọi chuỗi (kể cả key và tên type) dùng chung
một bảng nên chỉ lưu một lần, collection có kiểu phần tử cố định được ghi packed
(không tốn byte tag cho từng phần tử). File v1 của bản đầu tiên vẫn đọc được.

Ghi xuống đĩa theo kiểu ghi file tạm rồi `File.Replace` nguyên tử, có file `.bak`
dự phòng, và `Flush(true)` để ép dữ liệu xuống đĩa thật.

## Số đo tham khảo

5000 entry hỗn hợp (int/float/string/Vector3), Windows, .NET 8:

```
Serialize      4.1 ms
Obfuscate      0.8 ms   (AES-256: 0.4 ms)
Deserialize    1.2 ms
File         114 KB  (22.9 byte/entry)
```

`List<int>` 1000 giá trị nhỏ: **1539 byte** (format cũ cần hơn 5005 byte).

## Mở scene sample

Sample **không** được import sẵn. Vào **Window ▸ Package Manager ▸ VTC Fast Save ▸ Samples ▸ Import**.

Unity copy sample vào `Assets/Samples/VTC Fast Save/<version>/Example/`, từ đó mở scene bình thường.

> **Vì sao phải import?** Package cài qua git URL nằm trong `Library/PackageCache` và ở
> chế độ read-only. Unity **cấm mở scene nằm trong package read-only** — báo
> *"It is not allowed to open a scene in a read-only package"*. Cơ chế Samples của UPM
> sinh ra chính để giải quyết việc này: nó copy sample sang `Assets/` nơi file ghi được.
