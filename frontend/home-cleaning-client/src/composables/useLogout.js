import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import { useNotifyStore } from '../stores/notify'

// Dang xuat dung chung cho menu tai khoan va menu ben trai
export function useLogout() {
  const auth = useAuthStore()
  const notify = useNotifyStore()
  const router = useRouter()
  return () => {
    auth.logout()
    notify.info('Bạn đã đăng xuất.')
    router.push({ name: 'login' })
  }
}
