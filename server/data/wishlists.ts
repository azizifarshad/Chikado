import type { WishlistData, WishlistEntry } from '~~/shared/types';

const BASE_ITEMS: WishlistEntry[] = [
  {
    id: 1,
    title: 'کفش ورزشی',
    price: 14000000,
    brand: 'PUMA Speedcat Ballet',
    size: '۳۶',
    colors: ['#ffffff', '#000000'],
    color: '#000000',
    shopUrl: 'https://example.com/shoes',
    image: '/images/wishlist-1.jpg',
  },
  {
    id: 2,
    title: 'ماگ سفالی دست‌ساز',
    price: 500000,
    brand: 'Ceramic Beaded Mug',
    colors: ['#d9d2c7'],
    color: '#d9d2c7',
    image: '/images/wishlist-2.jpg',
  },
  {
    id: 3,
    title: 'شمع پاییزی',
    price: 700000,
    brand: 'Pumpkin Candle',
    image: '/images/wishlist-3.jpg',
  },
  {
    id: 4,
    title: 'جا کلیدی فانتزی',
    price: 600000,
    brand: 'Ballet Keychain',
    image: '/images/wishlist-4.jpg',
    reservedBy: [{ id: 'x1', avatar: '/images/reserver-1.jpg' }],
  },
  {
    id: 5,
    title: 'کفش چرم مجلسی',
    price: 9800000,
    size: '۳۸',
    image: '/images/wishlist-1.jpg',
  },
  {
    id: 6,
    title: 'عطر زنانه خوشبو',
    price: 6500000,
    image: '/images/wishlist-2.jpg',
  },
  {
    id: 7,
    title: 'عینک آفتابی ترند',
    price: 2300000,
    image: '/images/wishlist-3.jpg',
  },
  {
    id: 8,
    title: 'کرم ضدآفتاب رنگی',
    price: 900000,
    image: '/images/wishlist-4.jpg',
  },
];

export const INITIAL_WISHLISTS: Record<string, WishlistData> = {
  me: {
    owner: {
      id: 'me',
      name: 'سارا',
      username: '@SARAA99',
      avatar: '/images/avatar-placeholder.jpg',
    },
    title: '✨ چیزهایی که دوست دارم',
    items: BASE_ITEMS.map((item) => ({
      ...item,
      // For owner: hide reservations so the surprise is preserved!
      reservedBy: undefined,
      reservedByMe: false,
    })),
  },
  u1: {
    owner: {
      id: 'u1',
      name: 'مریم',
      username: '@maryam_k',
      avatar: '/images/reserver-1.jpg',
    },
    title: 'لیست علاقه‌مندی‌های مریم',
    items: BASE_ITEMS.slice(0, 4),
  },
  u2: {
    owner: {
      id: 'u2',
      name: 'نیلوفر',
      username: '@niloo.r',
      avatar: '/images/reserver-2.jpg',
    },
    title: 'کادوهای پیشنهادی نیلوفر',
    items: BASE_ITEMS.slice(1, 3),
  },
  u3: {
    owner: {
      id: 'u3',
      name: 'علی',
      username: '@ali_88',
      avatar: '/images/reserver-3.jpg',
    },
    title: 'ویش‌لیست علی',
    items: [],
  },
  mahsa: {
    owner: {
      id: 'mahsa',
      name: 'مهسا',
      username: '@mahsa_art',
      avatar: '/images/reserver-1.jpg',
    },
    title: 'ایده‌های کادو مهسا',
    items: BASE_ITEMS.slice(2, 5),
  },
};
