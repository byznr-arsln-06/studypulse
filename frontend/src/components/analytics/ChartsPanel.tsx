'use client';

import React from 'react';
import {
  ArcElement,
  BarElement,
  CategoryScale,
  Chart as ChartJS,
  Filler,
  Legend,
  LinearScale,
  LineElement,
  PointElement,
  Tooltip,
} from 'chart.js';
import { Bar, Doughnut, Line } from 'react-chartjs-2';
import type {
  DailyStudyTrendDto,
  MockNetTrendDto,
  SubjectDistributionDto,
} from '@/types/api';

ChartJS.register(
  CategoryScale,
  LinearScale,
  PointElement,
  LineElement,
  BarElement,
  ArcElement,
  Tooltip,
  Legend,
  Filler
);

function formatShortDate(dateOnly: string): string {
  const parts = dateOnly.split('-');
  if (parts.length !== 3) {
    return dateOnly;
  }
  return `${parts[2]}.${parts[1]}`;
}

export function StudyTrendChart({ data }: { data: DailyStudyTrendDto[] }) {
  const chartData = {
    labels: data.map((d) => formatShortDate(d.date)),
    datasets: [
      {
        label: 'Çalışma (dk)',
        data: data.map((d) => d.studyMinutes),
        backgroundColor: 'rgba(79, 70, 229, 0.78)',
        borderRadius: 6,
        yAxisID: 'y',
      },
      {
        label: 'Çözülen Soru',
        data: data.map((d) => d.questionsSolved),
        backgroundColor: 'rgba(13, 148, 136, 0.75)',
        borderRadius: 6,
        yAxisID: 'y1',
      },
    ],
  };

  return (
    <div style={{ height: '280px' }}>
      <Bar
        data={chartData}
        options={{
          responsive: true,
          maintainAspectRatio: false,
          interaction: { mode: 'index', intersect: false },
          plugins: {
            legend: { position: 'top' },
          },
          scales: {
            y: {
              type: 'linear',
              position: 'left',
              beginAtZero: true,
              title: { display: true, text: 'Dakika' },
            },
            y1: {
              type: 'linear',
              position: 'right',
              beginAtZero: true,
              grid: { drawOnChartArea: false },
              title: { display: true, text: 'Soru' },
            },
          },
        }}
      />
    </div>
  );
}

export function MockNetChart({ data }: { data: MockNetTrendDto[] }) {
  const chartData = {
    labels: data.map((m) => `${m.title} (${formatShortDate(m.examDate)})`),
    datasets: [
      {
        label: 'Toplam Net',
        data: data.map((m) => m.totalNet),
        borderColor: '#4f46e5',
        backgroundColor: 'rgba(79, 70, 229, 0.14)',
        tension: 0.3,
        fill: true,
        pointRadius: 5,
        pointHoverRadius: 7,
      },
    ],
  };

  return (
    <div style={{ height: '280px' }}>
      <Line
        data={chartData}
        options={{
          responsive: true,
          maintainAspectRatio: false,
          plugins: {
            legend: { position: 'top' },
          },
          scales: {
            y: {
              beginAtZero: true,
              title: { display: true, text: 'Net' },
            },
          },
        }}
      />
    </div>
  );
}

export function SubjectDistributionChart({
  data,
}: {
  data: SubjectDistributionDto[];
}) {
  const chartData = {
    labels: data.map((d) => d.subjectName),
    datasets: [
      {
        label: 'Çalışma (dk)',
        data: data.map((d) => d.studyMinutes),
        backgroundColor: data.map((d) => d.colorHex || '#4f46e5'),
        borderWidth: 2,
        borderColor: '#ffffff',
      },
    ],
  };

  return (
    <div style={{ height: '260px' }}>
      <Doughnut
        data={chartData}
        options={{
          responsive: true,
          maintainAspectRatio: false,
          plugins: {
            legend: { position: 'bottom' },
          },
        }}
      />
    </div>
  );
}
