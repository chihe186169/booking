import { useState } from 'react'
import { KeyRound, PlugZap, RotateCcw, Save, ServerOff, ShieldAlert } from 'lucide-react'
import { api, toApiError, type ApiError, type IntegrationMode, type IntegrationSetting } from '../lib/api-client'
import { useApp } from '../lib/app-context'
import { formatDateTime } from '../lib/labels'
import { inputClass, labelClass } from '../lib/styles'
import { useResource } from '../lib/use-resource'
import { Button } from './Button'
import { ConfirmDialog } from './ConfirmDialog'
import { ErrorState, InlineError, LoadingState } from './Feedback'
import { HotelOpsPanel } from './HotelOpsPanel'
import { Modal } from './Modal'
import { SimulationPanel } from './SimulationPanel'
import { Badge } from './StatusBadge'

const MODES: { value: IntegrationMode; title: string; description: string; icon: typeof ServerOff }[] = [
  {
    value: 'STANDALONE',
    title: 'Chạy độc lập',
    description: 'Không gọi HotelOps. Sự kiện gửi đi giữ trạng thái chờ; có thể mô phỏng phản hồi trạng thái phòng.',
    icon: ServerOff,
  },
  {
    value: 'INTEGRATED',
    title: 'Tích hợp HotelOps',
    description: 'Đồng bộ phòng và gửi thao tác tới API HotelOps. Lỗi được ghi nhận, không giả lập thành công.',
    icon: PlugZap,
  },
]

/** @ears .sdd/features/booking-simulator/SPEC.md#REQ-069 #REQ-071 #REQ-081 #REQ-082 #REQ-112 */
export function SettingsPanel({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { setting, settingError, refreshAll } = useApp()
  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Cài đặt mô phỏng"
      description="Chế độ tích hợp, địa chỉ HotelOps và reset dữ liệu Simulator."
      size="lg"
    >
      {open &&
        (setting ? (
          <div className="space-y-8">
            {setting.mode === 'INTEGRATED' && <HotelOpsPanel />}
            <ModeSection key={setting.updatedAt} setting={setting} />
            {setting.mode === 'STANDALONE' && <SimulationPanel />}
            <ResetSection mode={setting.mode} />
          </div>
        ) : settingError ? (
          <ErrorState error={settingError} onRetry={refreshAll} />
        ) : (
          <LoadingState />
        ))}
    </Modal>
  )
}

function ModeSection({ setting }: { setting: IntegrationSetting }) {
  const { notify, refreshAll, hotelOps } = useApp()
  const [mode, setMode] = useState<IntegrationMode>(setting.mode)
  const [url, setUrl] = useState(setting.hotelOpsBaseUrl)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)
  const dirty = mode !== setting.mode || url.trim() !== setting.hotelOpsBaseUrl

  const save = async () => {
    setSaving(true)
    setError(null)
    try {
      const saved = await api.updateMode(mode, url.trim())
      notify({
        tone: 'success',
        title: 'Đã lưu cấu hình tích hợp',
        detail: saved.mode === 'INTEGRATED' ? `Đồng bộ với ${saved.hotelOpsBaseUrl}` : 'Simulator chạy độc lập.',
      })
      refreshAll()
    } catch (err) {
      setError(toApiError(err))
    } finally {
      setSaving(false)
    }
  }

  return (
    <section aria-labelledby="mode-heading" className="space-y-4">
      <div>
        <h3 id="mode-heading" className="text-base font-semibold">
          Chế độ tích hợp
        </h3>
        <p className="text-sm text-muted">Cập nhật lần cuối {formatDateTime(setting.updatedAt)}</p>
      </div>

      <fieldset className="grid gap-3 sm:grid-cols-2">
        <legend className="sr-only">Chọn chế độ</legend>
        {MODES.map(({ value, title, description, icon: Icon }) => {
          const checked = mode === value
          return (
            <label
              key={value}
              className={`flex cursor-pointer gap-3 rounded-lg border p-4 transition-colors duration-150 has-focus-visible:outline-2 has-focus-visible:outline-accent ${
                checked ? 'border-accent bg-accent-soft' : 'border-line hover:border-line-strong'
              }`}
            >
              <input
                type="radio"
                name="mode"
                value={value}
                checked={checked}
                onChange={() => setMode(value)}
                className="sr-only"
              />
              <Icon className={`mt-0.5 size-5 shrink-0 ${checked ? 'text-accent' : 'text-subtle'}`} aria-hidden />
              <span>
                <span className="block font-semibold">{title}</span>
                <span className="mt-0.5 block text-sm text-muted">{description}</span>
              </span>
            </label>
          )
        })}
      </fieldset>

      <div>
        <label className={labelClass} htmlFor="hotelops-url">
          Địa chỉ HotelOps
        </label>
        <input
          id="hotelops-url"
          className={`${inputClass} font-mono`}
          value={url}
          inputMode="url"
          placeholder="https://localhost:7443"
          onChange={(e) => setUrl(e.target.value)}
        />
      </div>

      <div className="flex items-start gap-3 rounded-lg border border-line bg-canvas p-3">
        <KeyRound className="mt-0.5 size-4 shrink-0 text-subtle" aria-hidden />
        <div className="min-w-0 text-sm">
          <p className="flex flex-wrap items-center gap-2">
            <span className="font-medium">API Key tích hợp HotelOps</span>
            {hotelOps &&
              (hotelOps.hasApiKey ? (
                <Badge tone="success">Đã cấu hình</Badge>
              ) : (
                <Badge tone="warn">Chưa cấu hình</Badge>
              ))}
          </p>
          <p className="mt-1 text-muted">
            Khóa hệ thống được đọc từ cấu hình phía server (User Secrets{' '}
            <code className="font-mono text-ink">Integration:HotelOps:ApiKey</code>) và không bao giờ hiển thị hoặc nhập
            trên giao diện. Không dùng tài khoản hay ca làm việc của nhân viên nào.
          </p>
        </div>
      </div>

      <InlineError error={error} />
      <div className="flex justify-end">
        <Button
          variant="primary"
          icon={<Save className="size-4" aria-hidden />}
          loading={saving}
          disabled={!dirty || !url.trim()}
          onClick={save}
        >
          Lưu cấu hình
        </Button>
      </div>
    </section>
  )
}

/**
 * Reset chỉ cho phép ở STANDALONE; ở INTEGRATED nút bị vô hiệu hóa và hiển thị lý do.
 * @ears .sdd/features/booking-simulator/SPEC.md#REQ-112
 */
function ResetSection({ mode }: { mode: IntegrationMode }) {
  const integrated = mode === 'INTEGRATED'
  const { notify, refreshAll, dataVersion } = useApp()
  const preview = useResource(() => api.resetPreview(), [dataVersion])
  const [confirming, setConfirming] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<ApiError | null>(null)

  const runReset = async () => {
    setBusy(true)
    setError(null)
    try {
      const result = await api.reset()
      setConfirming(false)
      notify({
        tone: 'success',
        title: 'Đã reset dữ liệu Simulator',
        detail: `Xóa ${result.bookings} booking, ${result.bookingEvents} bản ghi trao đổi.`,
      })
      refreshAll()
    } catch (err) {
      setError(toApiError(err))
    } finally {
      setBusy(false)
    }
  }

  const scope = preview.data
  const rows = scope
    ? [
        ['Booking', scope.bookings],
        ['Bản ghi trao đổi dữ liệu', scope.bookingEvents],
        ['Lịch sử chuyển phòng', scope.roomMoveHistories],
        ['Biên nhận inbound', scope.inboundReceipts],
      ]
    : []

  return (
    <section aria-labelledby="reset-heading" className="space-y-4 border-t border-line pt-6">
      <div>
        <h3 id="reset-heading" className="text-base font-semibold">
          Reset dữ liệu mô phỏng
        </h3>
        <p className="text-sm text-muted">
          Chỉ tác động database Simulator. Không gửi lệnh nào tới HotelOps; phòng có trạng thái nhận từ HotelOps được
          giữ nguyên.
        </p>
      </div>

      {preview.error ? (
        <ErrorState error={preview.error} onRetry={preview.reload} />
      ) : !scope ? (
        <LoadingState label="Đang tính phạm vi reset…" />
      ) : (
        <div className="rounded-lg border border-line">
          <dl className="grid grid-cols-2 divide-line sm:grid-cols-4 sm:divide-x">
            {rows.map(([label, count]) => (
              <div key={label} className="px-4 py-3">
                <dt className="text-xs text-muted">{label}</dt>
                <dd className="num text-xl font-semibold">{count}</dd>
              </div>
            ))}
          </dl>
          <p className="border-t border-line px-4 py-2.5 text-sm text-muted">
            Giữ nguyên phòng nguồn HotelOps:{' '}
            {scope.preservedHotelOpsRoomCodes.length ? (
              <span className="font-mono text-ink">{scope.preservedHotelOpsRoomCodes.join(', ')}</span>
            ) : (
              'không có'
            )}
          </p>
        </div>
      )}

      <div className="flex flex-wrap items-center justify-end gap-3">
        {integrated && (
          <p id="reset-disabled-reason" className="text-sm text-muted">
            Đang ở chế độ Tích hợp HotelOps: không cho phép reset. Chuyển sang Chạy độc lập để reset dữ liệu.
          </p>
        )}
        <Button
          variant="danger"
          icon={<RotateCcw className="size-4" aria-hidden />}
          disabled={!scope || integrated}
          aria-describedby={integrated ? 'reset-disabled-reason' : undefined}
          onClick={() => {
            setError(null)
            setConfirming(true)
          }}
        >
          Reset dữ liệu…
        </Button>
      </div>

      <ConfirmDialog
        open={confirming}
        title="Xác nhận reset dữ liệu"
        confirmLabel="Reset ngay"
        tone="danger"
        requireText="RESET"
        busy={busy}
        error={error}
        onConfirm={runReset}
        onClose={() => setConfirming(false)}
      >
        <p className="flex gap-2">
          <ShieldAlert className="mt-0.5 size-4 shrink-0 text-danger" aria-hidden />
          Toàn bộ booking và bản ghi trao đổi sẽ bị xóa vĩnh viễn, phòng trở về dữ liệu mẫu. Thao tác không thể hoàn tác.
        </p>
      </ConfirmDialog>
    </section>
  )
}
