// Semua konten portofolio ada di sini. Ubah file ini, bukan komponennya.

export const profile = {
  name: "Ibrahim",
  nickname: "Baim",
  role: "Information Systems Student · AI Creator · Software Engineer",
  location: "Pekanbaru, Indonesia",
  tagline:
    "Membangun produk digital di persimpangan software engineering, AI, dan bisnis.",
  about: [
    "Mahasiswa Sistem Informasi di Politeknik Caltex Riau (PCR) dengan minat pada web & mobile development, business intelligence, dan machine learning.",
    "Di luar kampus, saya menjalankan usaha produk lokal dan perdagangan internasional, sehingga terbiasa melihat teknologi dari sisi kebutuhan bisnis.",
  ],
  email: "email@contoh.com", // TODO: ganti
  socials: [
    { label: "GitHub", href: "https://github.com/" }, // TODO
    { label: "LinkedIn", href: "https://linkedin.com/in/" }, // TODO
    { label: "Instagram", href: "https://instagram.com/" }, // TODO
  ],
  cvUrl: "/cv.pdf", // TODO: taruh file cv.pdf di folder public/
};

export const skills: { group: string; items: string[] }[] = [
  { group: "Web", items: ["TypeScript", "React", "Next.js", "Tailwind CSS"] },
  { group: "Mobile", items: ["Kotlin", "Jetpack Compose"] },
  { group: "Data & AI", items: ["Business Intelligence", "Machine Learning"] },
  { group: "Quality & Governance", items: ["Software Testing", "IT Audit"] },
  { group: "Tools", items: ["Claude Code", "Windsurf", "Antigravity", "Git"] },
];

export type Project = {
  title: string;
  description: string;
  tags: string[];
  href?: string;
  repo?: string;
  image?: string; // path di public/, mis. "/projects/kdmp.png"
};

export const projects: Project[] = [
  {
    title: "Proyek Koperasi Desa Merah Putih",
    description:
      "TODO: ringkasan proyek, peran Anda, dan hasilnya dalam 1–2 kalimat.",
    tags: ["Riset", "Sistem Informasi"],
  },
  {
    title: "Aplikasi Mobile (Kotlin)",
    description: "TODO: deskripsi aplikasi Jetpack Compose Anda.",
    tags: ["Kotlin", "Jetpack Compose"],
  },
  {
    title: "Dashboard Business Intelligence",
    description: "TODO: deskripsi dashboard / analisis data.",
    tags: ["BI", "Data"],
  },
];

export type Experience = {
  period: string;
  title: string;
  org: string;
  points: string[];
};

export const experiences: Experience[] = [
  {
    period: "20XX – sekarang",
    title: "Founder",
    org: "Usaha Produk Lokal",
    points: ["Madu, kerupuk cabe, bakso, dan tahu bakso. TODO: capaian."],
  },
  {
    period: "20XX – sekarang",
    title: "International Trading",
    org: "Gadget & Travel Umrah",
    points: ["MacBook, iPhone, dan paket Umrah. TODO: capaian."],
  },
];
