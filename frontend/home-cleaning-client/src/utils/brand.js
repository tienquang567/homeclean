// Ten hien thi cua website: doi o day la doi moi noi (D54)
export const APP_NAME = 'HomeClean'

export function pageTitle(title) {
  return title ? `${title} · ${APP_NAME}` : `${APP_NAME} – Dịch vụ dọn dẹp tại nhà Hà Nội`
}
