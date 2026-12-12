/** Arayüzün bütün metinleri (docs/conventions.md: kullanıcıya görünen metin yalnız buradan). */
export const tr = {
  appNamePrimary: 'ŞİRKET',
  appNameAccent: 'KARNESİ',
  mainMenu: 'Ana menü',
  menu: ['Karne', 'Teklif Hattı', 'İşler ve Gelir', 'Giderler', 'Hedefler', 'Ayarlar'],
  comingSoon: 'YAKINDA',
  versionLine: (version: string) => `Şirket Karnesi v${version}`,
  versionSubline: 'walking skeleton',
  signInLater: "Oturum açma bir sonraki spec'te",
  status: {
    title: 'Sistem durumu',
    subtitle: 'Uygulama, API ve veritabanı arasındaki bağlantı',
    checking: 'kontrol ediliyor…',
    lastChecked: (when: string) => `son kontrol: ${when}`,
    cards: {
      app: 'UYGULAMA',
      api: 'API',
      database: 'VERİTABANI',
    },
    pill: {
      running: 'ÇALIŞIYOR',
      connected: 'BAĞLI',
      checking: 'KONTROL EDİLİYOR',
      unreachable: 'ULAŞILAMIYOR',
      unknown: 'BİLİNMİYOR',
    },
    value: {
      pending: '…',
      noResponse: 'Yanıt yok',
      unknown: '—',
      version: (version: string) => `v${version}`,
      postgres: (major: number) => `PostgreSQL ${String(major)}`,
    },
    detail: {
      loadedInBrowser: 'Tarayıcıda yüklendi',
      waiting: 'Yanıt bekleniyor',
      apiResponseTime: (ms: number) => `Yanıt süresi ${String(ms)} ms`,
      apiUnreachable: 'Sunucuya bağlanılamadı',
      databaseConnected: 'Bağlantı doğrulandı',
      databaseUnreachable: 'Bağlantı kurulamadı',
      databaseUnknown: 'API yanıt vermediği için denetlenemedi',
    },
    apiError: {
      title: 'Sunucuya ulaşılamıyor',
      body: 'İnternet bağlantınızı kontrol edip tekrar deneyin. Sorun sürerse sistem yöneticisine bildirin.',
    },
    databaseError: {
      title: 'Veritabanına ulaşılamıyor',
      body: 'Sunucu çalışıyor ama veritabanı yanıt vermiyor. Sorun sürerse sistem yöneticisine bildirin.',
    },
    retry: 'Tekrar dene',
    purposeTitle: 'BU İSKELETİN AMACI',
    purposeBody:
      "Tarayıcı → uygulama → API → veritabanı zincirinin uçtan uca çalıştığını gösterir. Menüdeki ekranlar sonraki spec'lerde açılır; tutar ve iş verisi bu sayfada yoktur.",
  },
  time: {
    today: (hhmm: string) => `bugün ${hhmm}`,
  },
} as const;
