/** Arayüzün bütün metinleri (docs/conventions.md: kullanıcıya görünen metin yalnız buradan). */
export const tr = {
  appNamePrimary: 'ŞİRKET',
  appNameAccent: 'KARNESİ',
  mainMenu: 'Ana menü',
  menu: ['Karne', 'Teklif Hattı', 'İşler ve Gelir', 'Giderler', 'Hedefler', 'Ayarlar'],
  comingSoon: 'YAKINDA',
  versionLine: (version: string) => `Şirket Karnesi v${version}`,
  versionSubline: 'walking skeleton',
  roles: { owner: 'SAHİP', sales: 'SATIŞ', finance: 'FİNANS', viewer: 'GÖRÜNTÜLEYİCİ' },
  signOut: 'Çıkış yap',
  welcome: (org: string) =>
    `Hoş geldiniz. ${org} kurumu oluşturuldu; bu alanda yalnız kurumunuzun verisi görünür.`,
  sessionChecking: 'Oturum kontrol ediliyor…',
  auth: {
    signIn: {
      title: 'Giriş yapın',
      subtitle: 'Şirket Karnesi hesabınızla devam edin.',
      email: 'E-posta',
      password: 'Parola',
      rememberMe: 'Beni hatırla (14 gün)',
      submit: 'Giriş yap',
      submitting: 'Giriş yapılıyor…',
      switchText: 'Kurumunuz henüz yok mu?',
      switchLink: 'Kurum oluşturun',
    },
    signUp: {
      title: 'Kurumunuzu oluşturun',
      subtitle: 'Kaydı yapan kişi kurumun sahibi olur. Ekip arkadaşlarınızı sonra davet edersiniz.',
      organizationName: 'Kurum adı',
      organizationPlaceholder: 'Şirketinizin adı',
      fullName: 'Ad soyad',
      email: 'E-posta',
      password: 'Parola',
      passwordHint: 'En az 12 karakter. Uzun bir cümle iyi bir paroladır.',
      currency: 'Para birimi',
      currencyHint: 'Kurumun tüm tutarları bu para biriminde tutulur; sonradan değiştirilemez.',
      currencies: { TRY: 'TRY — Türk lirası', USD: 'USD — ABD doları', EUR: 'EUR — Euro' },
      submit: 'Kurumu oluştur',
      submitting: 'Kurum oluşturuluyor…',
      switchText: 'Hesabınız var mı?',
      switchLink: 'Giriş yapın',
    },
    emailPlaceholder: 'ad@sirket.com',
    laterNote:
      "Google ve Microsoft ile giriş, parola sıfırlama ve e-posta doğrulama sonraki spec'lerde.",
    alerts: {
      invalid: {
        title: 'E-posta veya parola hatalı',
        body: 'Bilgilerinizi kontrol edip tekrar deneyin.',
      },
      locked: {
        title: 'Hesap geçici olarak kilitlendi',
        body: 'Çok sayıda hatalı deneme yapıldı. 15 dakika sonra tekrar deneyin.',
      },
      tooMany: { title: 'Çok fazla deneme', body: 'Lütfen bir dakika bekleyip tekrar deneyin.' },
      emailTaken: {
        title: 'Bu e-posta ile bir hesap var',
        body: 'Giriş yapmayı deneyin. Hesap size ait değilse sistem yöneticisine bildirin.',
      },
      error: {
        title: 'Sunucuya ulaşılamıyor',
        body: 'İnternet bağlantınızı kontrol edip tekrar deneyin. Sorun sürerse sistem yöneticisine bildirin.',
      },
    },
    fieldErrors: {
      organizationName: {
        required: 'Kurum adı gerekli.',
        tooLong: 'Kurum adı en fazla 100 karakter olabilir.',
      },
      fullName: {
        required: 'Ad soyad gerekli.',
        tooLong: 'Ad soyad en fazla 100 karakter olabilir.',
      },
      email: { required: 'E-posta gerekli.', invalid: 'Geçerli bir e-posta adresi girin.' },
      password: {
        required: 'Parola gerekli.',
        tooShort: 'Parola en az 12 karakter olmalı.',
        tooLong: 'Parola en fazla 128 karakter olabilir.',
      },
      currency: { invalid: 'Para birimi seçin.' },
      fallback: 'Bu alanı kontrol edin.',
    },
  },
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
