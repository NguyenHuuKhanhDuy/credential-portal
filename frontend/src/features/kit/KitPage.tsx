import { useState, type ReactNode } from 'react'
import {
  Alert,
  Avatar,
  AvatarGroup,
  Badge,
  BulkBar,
  Button,
  Card,
  Checkbox,
  ConfirmDialog,
  Dialog,
  DeviceItem,
  EmptyState,
  Field,
  Input,
  InputWithIcon,
  IconAlert,
  IconBell,
  IconDownload,
  IconLock,
  IconMonitor,
  IconMore,
  IconPlus,
  IconSearch,
  IconShield,
  IconUsers,
  Kbd,
  Menu,
  MenuItem,
  MenuLabel,
  MenuSeparator,
  OtpInput,
  Pager,
  PagerBar,
  Perm,
  PermGroup,
  PermResource,
  Progress,
  Radio,
  RoleItem,
  SaveBar,
  Segmented,
  Select,
  Skeleton,
  Switch,
  Table,
  TableWrap,
  Tag,
  Textarea,
  ThemeOptionCard,
  ThemeToggleButton,
  Tooltip,
  useToast,
  CellUser,
  Banner,
  Checklist,
  Dash,
  DescriptionList,
  DiffTable,
  Dropzone,
  Mono,
  NotifItem,
  NotifList,
  Slot,
  Stat,
  Steps,
  StrengthMeter,
  Th,
  TreeCell,
  TreeToggle,
  Widget,
} from '@/shared/ui'
import { useTheme } from '@/shared/theme/ThemeProvider'

/** UI Kit preview page (/_kit), dev/staging only. Every component used in screens must appear here with its states. */

function Section({ id, title, children }: { id: string; title: string; children: ReactNode }) {
  return (
    <section id={id} className="ui-stack ui-stack--lg">
      <h2 className="ui-heading">{title}</h2>
      {children}
    </section>
  )
}

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="ui-stack ui-stack--sm">
      <span className="ui-caption">{label}</span>
      <div className="ui-row">{children}</div>
    </div>
  )
}

const TOKENS = [
  'bg',
  'surface',
  'surface-2',
  'border',
  'border-strong',
  'text',
  'text-muted',
  'primary',
  'primary-soft',
  'success',
  'success-soft',
  'warning',
  'warning-soft',
  'danger',
  'danger-soft',
]

export function KitPage() {
  const { resolved } = useTheme()
  const toast = useToast()
  const [seg, setSeg] = useState('a')
  const [dlg, setDlg] = useState(false)
  const [confirm, setConfirm] = useState(false)
  const [otp, setOtp] = useState('')
  const [perm, setPerm] = useState(true)
  const [open, setOpen] = useState(true)
  const [page, setPage] = useState(2)

  return (
    <div className="ui-container">
      <div className="ui-page-head">
        <div>
          <h1 className="ui-display">UI Kit</h1>
          <p className="ui-page-desc">
            Bộ UI nội bộ — chế độ {resolved === 'dark' ? 'tối' : 'sáng'}. Chỉ hiển thị ở dev/staging.
          </p>
        </div>
        <div className="ui-toolbar ui-spacer">
          <ThemeToggleButton soft />
        </div>
      </div>

      <Section id="foundations" title="Nền tảng">
        <div className="ui-grid ui-grid--3">
          {TOKENS.map((t) => (
            <div key={t} className="ui-device">
              <span className="ui-device__icon" aria-hidden="true">
                <Swatch token={t} />
              </span>
              <span className="ui-device__text">
                <span className="ui-device__title">--{t}</span>
              </span>
            </div>
          ))}
        </div>
        <Row label="Typography">
          <span className="ui-display">Display 28</span>
          <span className="ui-heading">Heading 18</span>
          <span className="ui-strong">Strong 14</span>
          <span className="ui-muted">Muted</span>
          <span className="ui-meta">Meta 12.5</span>
        </Row>
      </Section>

      <Section id="controls" title="Control & ma trận trạng thái">
        <Row label="Button · variant">
          <Button variant="primary">Primary</Button>
          <Button variant="secondary">Secondary</Button>
          <Button variant="ghost">Ghost</Button>
          <Button variant="danger">Danger</Button>
          <Button variant="soft">Soft</Button>
          <Button link variant="ghost">
            Link
          </Button>
        </Row>
        <Row label="Button · size/icon/loading/disabled">
          <Button variant="primary" size="sm">
            Small
          </Button>
          <Button variant="primary" size="lg">
            Large
          </Button>
          <Button variant="secondary" icon aria-label="Thêm">
            <IconPlus />
          </Button>
          <Button variant="primary" loading>
            Đang lưu
          </Button>
          <Button variant="primary" disabled>
            Disabled
          </Button>
        </Row>
        <Row label="Button · hover/focus (forced)">
          <Button variant="primary" className="is-hover">
            Hover
          </Button>
          <Button variant="primary" className="is-focus">
            Focus
          </Button>
        </Row>
        <div className="ui-grid ui-grid--3">
          <Field label="Mặc định" help="Văn bản trợ giúp">
            {({ id, describedBy }) => <Input id={id} aria-describedby={describedBy} placeholder="Nhập…" />}
          </Field>
          <Field label="Lỗi" error="Email không hợp lệ" required>
            {({ id, describedBy, invalid }) => (
              <Input id={id} aria-describedby={describedBy} invalid={invalid} defaultValue="abc" />
            )}
          </Field>
          <Field label="Disabled">
            {({ id }) => <Input id={id} disabled defaultValue="Không sửa được" />}
          </Field>
          <Field label="Select">
            {({ id }) => (
              <Select id={id}>
                <option>Phòng ban của mình</option>
                <option>Toàn công ty</option>
              </Select>
            )}
          </Field>
          <Field label="Có icon">
            {({ id }) => <InputWithIcon id={id} icon={<IconSearch />} placeholder="Tìm kiếm…" />}
          </Field>
          <Field label="Textarea">{({ id }) => <Textarea id={id} placeholder="Ghi chú" />}</Field>
        </div>
        <Row label="Checkbox · Radio · Switch">
          <Checkbox aria-label="off" />
          <Checkbox aria-label="on" defaultChecked />
          <Checkbox aria-label="mixed" mixed />
          <Checkbox aria-label="disabled" disabled />
          <Radio name="r" aria-label="r1" defaultChecked />
          <Radio name="r" aria-label="r2" />
          <Switch aria-label="s1" />
          <Switch aria-label="s2" defaultChecked />
        </Row>
        <Row label="Badge">
          <Badge>Mặc định</Badge>
          <Badge tone="primary">Quản trị viên</Badge>
          <Badge tone="success" dot>
            Hoạt động
          </Badge>
          <Badge tone="warning" dot>
            Chờ chấp nhận
          </Badge>
          <Badge tone="danger" dot>
            Bị khoá
          </Badge>
          <Badge tone="outline">Outline</Badge>
          <Badge tone="warning" small>
            Nhạy cảm
          </Badge>
        </Row>
        <Row label="Tag">
          <Tag>Tĩnh</Tag>
          <Tag onRemove={() => undefined} removeLabel="Gỡ">
            Gỡ được
          </Tag>
          <Tag pressed onToggle={() => undefined}>
            Đang chọn
          </Tag>
        </Row>
        <Row label="Avatar">
          <Avatar initials="MA" tone={1} />
          <Avatar initials="QB" tone={2} />
          <Avatar initials="NL" pending />
          <Avatar initials="TH" tone={5} size="sm" />
          <Avatar initials="GV" tone={6} size="lg" />
          <AvatarGroup>
            <Avatar initials="A" tone={1} size="sm" />
            <Avatar initials="B" tone={2} size="sm" />
          </AvatarGroup>
        </Row>
        <Row label="Segmented">
          <Segmented
            label="demo"
            value={seg}
            onChange={setSeg}
            items={[
              { value: 'a', label: 'Quyền hạn', count: '12/24' },
              { value: 'b', label: 'Thành viên', count: 14 },
              { value: 'c', label: 'Lịch sử' },
            ]}
          />
        </Row>
        <Row label="OTP">
          <div className="ui-grid">
            <OtpInput label="Mã xác thực" value={otp} onChange={setOtp} />
          </div>
        </Row>
        <Row label="Progress · Kbd · Skeleton">
          <Progress percent={54} />
          <Kbd>Ctrl+B</Kbd>
          <Skeleton width="120px" />
        </Row>
      </Section>

      <Section id="patterns" title="Điều hướng, bố cục & phản hồi">
        <Alert tone="info" title="Thông tin">
          Nội dung thông báo.
        </Alert>
        <Alert tone="success" title="Thành công" />
        <Alert
          tone="warning"
          title="Cảnh báo"
          actions={
            <Button variant="primary" size="sm">
              Bật ngay
            </Button>
          }
        >
          Có hành động kèm theo.
        </Alert>
        <Alert tone="danger" title="Lỗi">
          Không tải được dữ liệu.
        </Alert>
        <Row label="Toast / Dialog / Menu / Tooltip">
          <Button
            onClick={() =>
              toast.show({ tone: 'success', title: 'Đã lưu', text: 'Thay đổi đã được áp dụng.' })
            }
          >
            Toast
          </Button>
          <Button onClick={() => setDlg(true)}>Dialog</Button>
          <Button variant="danger" onClick={() => setConfirm(true)}>
            Xác nhận nguy hiểm
          </Button>
          <Menu
            trigger={
              <Button variant="secondary" icon aria-label="Thao tác">
                <IconMore />
              </Button>
            }
          >
            <MenuLabel>Thao tác</MenuLabel>
            <MenuItem icon={<IconShield />}>Đổi vai trò</MenuItem>
            <MenuItem icon={<IconLock />} hint="⌘L">
              Khoá tài khoản
            </MenuItem>
            <MenuSeparator />
            <MenuItem danger icon={<IconAlert />}>
              Xoá
            </MenuItem>
          </Menu>
          <Tooltip label="Thu gọn" hint="Ctrl+B">
            <Button variant="ghost" icon aria-label="Tip">
              <IconBell />
            </Button>
          </Tooltip>
        </Row>
        <Dialog
          open={dlg}
          onOpenChange={setDlg}
          title="Mời người dùng"
          description="Gửi email mời tạo tài khoản."
          icon={<IconUsers />}
          iconTone="primary"
          footer={
            <>
              <Button onClick={() => setDlg(false)}>Huỷ</Button>
              <Button variant="primary" onClick={() => setDlg(false)}>
                Gửi lời mời
              </Button>
            </>
          }
        >
          <Field label="Email">{({ id }) => <Input id={id} placeholder="ten@congty.vn" />}</Field>
        </Dialog>
        <ConfirmDialog
          open={confirm}
          onOpenChange={setConfirm}
          danger
          title="Khoá 3 tài khoản?"
          description="Họ sẽ bị đăng xuất ngay."
          icon={<IconLock />}
          confirmLabel="Khoá"
          cancelLabel="Huỷ"
          onConfirm={() => setConfirm(false)}
        />
        <Card
          title="Card"
          desc="Mô tả"
          actions={<Button size="sm">Hành động</Button>}
          footer={
            <Button variant="primary" size="sm">
              Lưu
            </Button>
          }
        >
          Nội dung card
        </Card>
        <TableWrap>
          <Table>
            <thead>
              <tr>
                <th scope="col">Người dùng</th>
                <th scope="col">Trạng thái</th>
                <th scope="col" className="ui-num">
                  Số
                </th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <th scope="row">
                  <CellUser name="Nguyễn Minh Anh" sub="minhanh@congty.vn" initials="MA" tone={1} />
                </th>
                <td>
                  <Badge tone="success" dot>
                    Hoạt động
                  </Badge>
                </td>
                <td className="ui-num">12</td>
              </tr>
              <tr aria-selected="true">
                <th scope="row">
                  <CellUser name="Võ Ngọc Lan" sub="lan.vo@congty.vn" initials="NL" pending />
                </th>
                <td>
                  <Badge tone="warning" dot>
                    Chờ chấp nhận
                  </Badge>
                </td>
                <td className="ui-num">—</td>
              </tr>
            </tbody>
          </Table>
        </TableWrap>
        <PagerBar
          summary={
            <>
              Hiển thị <strong>1–8</strong> trên <strong>248</strong> người dùng
            </>
          }
        >
          <Pager
            page={page}
            totalPages={31}
            onPage={setPage}
            labels={{ nav: 'Phân trang', prev: 'Trang trước', next: 'Trang sau' }}
          />
        </PagerBar>
        <EmptyState title="Không có kết quả" text="Thử đổi bộ lọc." actions={<Button>Xoá bộ lọc</Button>} />
        <BulkBar
          label="Thao tác hàng loạt"
          summary={
            <>
              Đã chọn <strong>3</strong> người dùng
            </>
          }
        >
          <Button size="sm">
            <IconDownload />
            Xuất
          </Button>
        </BulkBar>
        <SaveBar float={false} message="3 thay đổi chưa lưu">
          <Button>Huỷ</Button>
          <Button variant="primary">Lưu thay đổi</Button>
        </SaveBar>
        <DeviceItem
          icon={<IconMonitor />}
          title="Chrome · Windows"
          sub="TP.HCM · đang hoạt động"
          trailing={<Badge tone="primary">Phiên này</Badge>}
        />
        <div className="ui-grid ui-grid--3">
          <ThemeOptionCard variant="light" label="Sáng" pressed onClick={() => undefined} />
          <ThemeOptionCard variant="dark" label="Tối" pressed={false} onClick={() => undefined} />
          <ThemeOptionCard variant="system" label="Theo hệ thống" pressed={false} onClick={() => undefined} />
        </div>
        <RoleItem mark="QL" tint={2} name="Quản lý" sub="Admin + Staff" count={14} current />
      </Section>

      <Section id="states" title="Quy tắc trạng thái & bản tối">
        <PermGroup
          name="Quản trị"
          tag="Lõi"
          desc="Người dùng, phòng ban, nhật ký"
          countLabel="7/13 quyền"
          percent={54}
          open={open}
          onToggle={() => setOpen((o) => !o)}
        >
          <PermResource
            name="Người dùng"
            checked={false}
            mixed
            onToggleAll={() => undefined}
            countLabel="5/8"
            selectAllLabel="Chọn tất cả"
            scope={{
              label: 'Phạm vi dữ liệu',
              value: 'department',
              onChange: () => undefined,
              options: [
                { value: 'department', label: 'Phòng ban của mình' },
                { value: 'company', label: 'Toàn công ty' },
              ],
            }}
          >
            <Perm
              title="Xem danh sách & hồ sơ"
              desc="Thấy danh sách nhân sự"
              checked={perm}
              onChange={setPerm}
            />
            <Perm
              title="Khoá / mở khoá tài khoản"
              desc="Chặn đăng nhập tạm thời"
              checked={false}
              badges={
                <Badge tone="warning" small>
                  Nhạy cảm
                </Badge>
              }
              onChange={() => undefined}
            />
            <Perm title="Cấp thêm" checked diff="added" diffLabel="+ Cấp thêm" onChange={() => undefined} />
            <Perm
              title="Gỡ bỏ"
              checked={false}
              diff="removed"
              diffLabel="− Gỡ bỏ"
              onChange={() => undefined}
            />
            <Perm title="Bị khoá (hệ thống)" checked locked onChange={() => undefined} />
          </PermResource>
        </PermGroup>
      </Section>

      <Section id="motion" title="Chuyển động">
        <Row label="Thời gian">
          <span>
            --motion-fast 120ms · --motion-base 180ms · --motion-enter 200ms · --motion-slow 240ms ·
            --motion-exit 140ms
          </span>
        </Row>
        <Row label="Đường cong">
          <span>--ease-out (hiện ra) · --ease-in (biến mất) · --ease-in-out (đổi kích thước)</span>
        </Row>
        <Row label="Quy tắc">
          <span className="ui-muted">
            Chỉ animate opacity và transform, không quá 300ms, không nảy, không chạy khi tải trang. Giảm
            chuyển động: chỉ mờ 100ms.
          </span>
        </Row>
      </Section>

      <Section id="admin" title="Quản trị hệ thống & vận hành">
        <Row label="Cây phòng ban">
          <table className="ui-table">
            <thead>
              <tr>
                <Th>Phòng ban</Th>
                <Th num>Thành viên</Th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <td>
                  <TreeCell toggle={<TreeToggle expanded label="Thu gọn Kinh doanh" />}>Kinh doanh</TreeCell>
                </td>
                <td className="ui-num">46</td>
              </tr>
              <tr>
                <td>
                  <TreeCell level={2}>Kinh doanh miền Bắc</TreeCell>
                </td>
                <td className="ui-num">18</td>
              </tr>
            </tbody>
          </table>
        </Row>
        <Row label="Thuộc tính">
          <DescriptionList
            items={[
              { label: 'Người thực hiện', value: 'Nguyễn Minh Anh' },
              { label: 'Mã sự kiện', value: <Mono>evt_01JF8Q2K7M</Mono> },
            ]}
          />
        </Row>
        <Row label="Trước / sau">
          <DiffTable
            field="Trường"
            before="Trước"
            after="Sau"
            emptyLabel="(trống)"
            rows={[{ field: 'Số điện thoại', after: '0903 412 778' }]}
          />
        </Row>
        <Row label="Thông báo">
          <NotifList boxed>
            <NotifItem icon={<IconBell />} unread unreadLabel="Chưa đọc" time="5 phút trước">
              Trần Quốc Bảo đã sửa quyền của vai trò Kế toán
            </NotifItem>
            <NotifItem icon={<IconBell />} unreadLabel="Chưa đọc" time="Hôm qua">
              Võ Ngọc Lan đã nhận lời mời
            </NotifItem>
          </NotifList>
        </Row>
        <Row label="Mật khẩu mới">
          <StrengthMeter level={3} />
          <Checklist
            items={[{ label: 'Ít nhất 12 ký tự', ok: true }, { label: 'Có chữ hoa, chữ thường và số' }]}
          />
        </Row>
        <Row label="Các bước">
          <Steps steps={['Tải file lên', 'Kiểm tra dữ liệu', 'Xong']} current={1} />
        </Row>
        <Row label="Vùng thả file">
          <Dropzone
            icon={<IconDownload />}
            title="Thả file CSV vào đây"
            text="hoặc chọn file từ máy"
            onOpen={() => undefined}
            onFiles={() => undefined}
          />
        </Row>
        <Row label="Banner">
          <Banner tone="info">Bảo trì 22:00–23:00 thứ Bảy, 20/12.</Banner>
        </Row>
        <Row label="Bảng điều khiển">
          <Dash>
            <Widget size={4}>
              <div className="ui-card__body">
                <Stat value="248" label="tài khoản" />
              </div>
            </Widget>
            <Slot>Chỗ của module nghiệp vụ</Slot>
          </Dash>
        </Row>
      </Section>
    </div>
  )
}

function Swatch({ token }: { token: string }) {
  // Deliberate exception on the kit page: it shows the color tokens.
  return (
    <span
      style={{
        width: 18,
        height: 18,
        borderRadius: 4,
        background: `var(--${token})`,
        border: '1px solid var(--border)',
      }}
    />
  )
}
