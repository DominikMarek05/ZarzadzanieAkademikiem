export const API_BASE = 'http://localhost:5084/api';
export const BACKEND_ORIGIN = 'http://localhost:5084';
export const FAULT_REPORTS_API_URL = `${API_BASE}/faultreports`;

export const MAX_PHOTO_BYTES = 5 * 1024 * 1024;
export const ALLOWED_IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp', 'image/gif'];

export const COMMON_AREA_PRESETS = [
    'Korytarz',
    'Kuchnia wspólna',
    'Łazienka wspólna',
    'Pralnia',
    'Świetlica',
    'Klatka schodowa',
];

export const STATUS_META = {
    Pending: {
        label: 'Oczekujące',
        badgeClass: 'status-pending',
        stepIndex: 1,
    },
    InProgress: {
        label: 'W trakcie naprawy',
        badgeClass: 'status-in-progress',
        stepIndex: 2,
    },
    Resolved: {
        label: 'Naprawione',
        badgeClass: 'status-resolved',
        stepIndex: 3,
    },
    Rejected: {
        label: 'Odrzucone',
        badgeClass: 'status-rejected',
        stepIndex: 3,
    },
};

export const STATUS_FILTER_OPTIONS = [
    { id: 'All', label: 'Wszystkie' },
    { id: 'Pending', label: 'Oczekujące' },
    { id: 'InProgress', label: 'W trakcie' },
    { id: 'Resolved', label: 'Naprawione' },
    { id: 'Rejected', label: 'Odrzucone' },
];

export function getStatusMeta(status) {
    return STATUS_META[status] || STATUS_META.Pending;
}

export function buildPhotoSrc(photoUrl) {
    return photoUrl ? `${BACKEND_ORIGIN}${photoUrl}` : null;
}

export function validatePhotoFile(file) {
    if (!file) return null;
    if (!ALLOWED_IMAGE_TYPES.includes(file.type)) {
        return 'Dozwolone są wyłącznie zdjęcia w formacie JPG, PNG, WEBP lub GIF.';
    }
    if (file.size > MAX_PHOTO_BYTES) {
        return 'Zdjęcie nie może przekraczać 5 MB.';
    }
    return null;
}

export function formatFileSize(bytes) {
    if (!bytes) return '0 KB';
    if (bytes < 1024 * 1024) {
        return `${Math.max(1, Math.round(bytes / 1024))} KB`;
    }
    return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
}
