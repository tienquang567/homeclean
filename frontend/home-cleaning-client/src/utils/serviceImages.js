import ac from '../assets/images/ac.webp'
import deep from '../assets/images/deep.webp'
import hero from '../assets/images/hero.webp'
import hourly from '../assets/images/hourly.webp'
import sofa from '../assets/images/sofa.webp'

// Anh minh hoa theo danh muc co san (id trong migration seed), dung khi Admin chua tai anh cho dich vu.
// Danh muc Admin them sau khong co trong bang -> ServiceImage hien bieu tuong.
const BY_CATEGORY = { 1: hourly, 2: deep, 3: ac, 4: sofa, 5: hero }

export const heroImage = hero
export const categoryImage = (categoryId) => BY_CATEGORY[categoryId] ?? null
