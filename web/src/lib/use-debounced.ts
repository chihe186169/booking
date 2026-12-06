import { useEffect, useState } from 'react'

/** Trả về giá trị sau khi ngừng thay đổi `ms` mili giây; dùng cho ô tìm kiếm. */
export function useDebounced<T>(value: T, ms: number): T {
  const [debounced, setDebounced] = useState(value)
  useEffect(() => {
    const id = window.setTimeout(() => setDebounced(value), ms)
    return () => window.clearTimeout(id)
  }, [value, ms])
  return debounced
}
