import React from 'react';
import Link from 'next/link';
import { HomeActions } from '@/components/auth/HomeActions';

const FEATURES = [
  {
    icon: 'bi-journal-check',
    title: 'Akıllı Müfredat & Konu Takibi',
    desc: 'YKS ve KPSS ders-konu ağaçlarında ilerlemeni, güven puanını ve eksik noktalarını takip et.',
  },
  {
    icon: 'bi-stopwatch',
    title: 'Kesintisiz Odak & Çalışma Odaları',
    desc: 'Pomodoro ve kronometre sayacı tüm sayfalarda senkron çalışır; arkadaşlarınla canlı odalarda odaklan.',
  },
  {
    icon: 'bi-graph-up-arrow',
    title: 'Net Analizi & Hata Defteri',
    desc: 'Günlük soru hedeflerini, deneme net grafiklerini ve fotoğraflı hata defterini tek merkezden yönet.',
  },
  {
    icon: 'bi-people-fill',
    title: 'Koç & Veli Ekosistemi',
    desc: 'Öğrenci davet kodu ile koçun ödev atasın, velin günlük çalışma ve deneme özetini takip etsin.',
  },
];

export default function HomePage() {
  return (
    <div className="min-vh-100 d-flex flex-column overflow-x-hidden">
      <header className="bg-white border-bottom py-3">
        <div className="container d-flex align-items-center justify-content-between">
          <div className="d-flex align-items-center gap-2">
            <span
              className="rounded-3 d-inline-flex align-items-center justify-content-center text-white fw-bold"
              style={{ width: '38px', height: '38px', backgroundColor: '#4f46e5' }}
            >
              SP
            </span>
            <span className="fs-5 fw-bold">StudyPulse</span>
          </div>
          <div className="d-flex align-items-center gap-2">
            <Link href="/login" className="btn btn-outline-secondary btn-sm px-3">
              Giriş Yap
            </Link>
            <Link href="/register" className="btn btn-primary btn-sm px-3">
              Kayıt Ol
            </Link>
          </div>
        </div>
      </header>

      <main className="container my-auto py-4 py-lg-5">
        <div className="row align-items-center g-4 g-lg-5">
          <div className="col-lg-6">
            <span className="badge rounded-pill text-bg-primary bg-opacity-10 text-primary px-3 py-2 mb-3 fw-semibold">
              YKS & KPSS Hazırlık Platformu
            </span>
            <h1 className="display-5 fw-bold mb-3 lh-sm">
              Sınav Hazırlığını Disiplinli ve Ölçülebilir Hale Getir
            </h1>
            <p className="lead text-secondary mb-4">
              StudyPulse; haftalık çalışma planı, Pomodoro odak sayacı, canlı
              çalışma odaları, hata defteri, aralıklı tekrar (SM-2) bilgi
              kartları ve koçluk takibini tek sade arayüzde birleştirir.
            </p>
            <HomeActions />
          </div>

          <div className="col-lg-6">
            <div className="row g-3">
              {FEATURES.map((item) => (
                <div key={item.title} className="col-sm-6">
                  <div className="sp-card sp-card-hover p-4 h-100">
                    <div
                      className="rounded-3 d-inline-flex align-items-center justify-content-center mb-3"
                      style={{
                        width: '44px',
                        height: '44px',
                        backgroundColor: '#eef2ff',
                        color: '#4f46e5',
                      }}
                    >
                      <i className={`bi ${item.icon} fs-5`} aria-hidden="true" />
                    </div>
                    <h2 className="h6 fw-bold mb-2">{item.title}</h2>
                    <p className="text-secondary small mb-0">{item.desc}</p>
                  </div>
                </div>
              ))}
            </div>
          </div>
        </div>
      </main>
    </div>
  );
}
