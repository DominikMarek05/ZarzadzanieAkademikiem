import { useState, useEffect, useRef } from 'react';
import {
    Wrench,
    DoorOpen,
    Building2,
    Camera,
    X,
    Send,
    RefreshCw,
    MapPin,
    CheckCircle2,
    AlertCircle,
    MessageSquare,
    Image as ImageIcon,
} from 'lucide-react';
import {
    COMMON_AREA_PRESETS,
    FAULT_REPORTS_API_URL,
    STATUS_FILTER_OPTIONS,
    buildPhotoSrc,
    formatFileSize,
    getStatusMeta,
    validatePhotoFile,
} from './faultReportHelpers';

export function FaultPhotoModal({ photoSrc, title, onClose }) {
    if (!photoSrc) return null;

    return (
        <div className="fault-modal-backdrop" onClick={onClose} role="dialog" aria-modal="true">
            <div className="fault-modal-card" onClick={(e) => e.stopPropagation()}>
                <div className="fault-modal-header">
                    <strong>{title || 'Załączone zdjęcie usterki'}</strong>
                    <button
                        type="button"
                        className="icon-button fault-modal-close"
                        onClick={onClose}
                        title="Zamknij podgląd"
                    >
                        <X size={20} />
                    </button>
                </div>
                <img src={photoSrc} alt={title || 'Zdjęcie usterki'} className="fault-modal-image" />
            </div>
        </div>
    );
}

function StatusProgressTracker({ status }) {
    const isRejected = status === 'Rejected';
    const meta = getStatusMeta(status);
    const steps = [
        { step: 1, label: 'Zgłoszono' },
        { step: 2, label: 'W realizacji' },
        { step: 3, label: isRejected ? 'Odrzucono' : 'Naprawione' },
    ];

    return (
        <div className="fault-progress" aria-label="Postęp realizacji zgłoszenia">
            {steps.map(({ step, label }) => {
                const isDone = meta.stepIndex >= step;
                const stateClass = isDone
                    ? isRejected && step === 3
                        ? 'rejected'
                        : 'active'
                    : '';
                return (
                    <div key={step} className={`fault-progress-step ${stateClass}`}>
                        <span className="fault-progress-dot" />
                        <span>{label}</span>
                    </div>
                );
            })}
        </div>
    );
}

function PhotoUploadField({ photoFile, previewUrl, onFileSelect, onClear }) {
    const fileInputRef = useRef(null);

    function handleInputChange(e) {
        const selected = e.target.files?.[0] || null;
        if (selected) {
            onFileSelect(selected);
        }
    }

    return (
        <div className="fault-upload-wrapper">
            <label htmlFor="repair-photo">Zdjęcie usterki (opcjonalnie)</label>
            <input
                ref={fileInputRef}
                id="repair-photo"
                type="file"
                accept="image/jpeg,image/png,image/webp,image/gif"
                className="fault-file-input-hidden"
                onChange={handleInputChange}
            />

            {!photoFile ? (
                <button
                    type="button"
                    className="fault-upload-dropzone"
                    onClick={() => fileInputRef.current?.click()}
                >
                    <Camera size={22} />
                    <div>
                        <strong>Kliknij, aby dodać zdjęcie problemu</strong>
                        <span>JPG, PNG, WEBP lub GIF · maksymalnie 5 MB</span>
                    </div>
                </button>
            ) : (
                <div className="fault-upload-preview">
                    {previewUrl && (
                        <img
                            src={previewUrl}
                            alt="Podgląd załączonego zdjęcia"
                            className="fault-upload-thumb"
                        />
                    )}
                    <div className="fault-upload-meta">
                        <strong>{photoFile.name}</strong>
                        <span>{formatFileSize(photoFile.size)}</span>
                    </div>
                    <button
                        type="button"
                        className="fault-remove-photo"
                        onClick={() => {
                            if (fileInputRef.current) fileInputRef.current.value = '';
                            onClear();
                        }}
                        title="Usuń zdjęcie"
                    >
                        <X size={16} /> Usuń
                    </button>
                </div>
            )}
        </div>
    );
}

function FaultReportCard({ report, onOpenPhoto }) {
    const meta = getStatusMeta(report.status);
    const photoSrc = buildPhotoSrc(report.photoUrl);
    const locationBadge = report.locationType === 'Room' ? 'Mój pokój' : 'Przestrzeń wspólna';

    return (
        <article className="fault-card">
            <div className="fault-card-top">
                <div className="fault-card-id-group">
                    <span className="fault-case-id">Zgłoszenie #{report.id}</span>
                    <span className="fault-location-tag">{locationBadge}</span>
                </div>
                <span className={`fault-status-badge ${meta.badgeClass}`}>{meta.label}</span>
            </div>

            <h3 className="fault-card-title">{report.title || 'Zgłoszenie usterki technicznej'}</h3>

            <div className="fault-card-meta">
                <span>
                    <MapPin size={13} /> {report.location || 'Nie określono lokalizacji'}
                </span>
                <span>Data zgłoszenia: {report.submissionDate}</span>
            </div>

            <p className="fault-card-description">{report.description}</p>

            <StatusProgressTracker status={report.status} />

            {photoSrc && (
                <button
                    type="button"
                    className="fault-photo-chip"
                    onClick={() => onOpenPhoto(photoSrc, report.title || `Zgłoszenie #${report.id}`)}
                >
                    <ImageIcon size={15} /> Zobacz załączone zdjęcie
                </button>
            )}

            {report.staffNote && (
                <div className="fault-staff-note">
                    <MessageSquare size={15} />
                    <div>
                        <strong>Komentarz personelu technicznego:</strong>
                        <p>{report.staffNote}</p>
                    </div>
                </div>
            )}
        </article>
    );
}

export function FaultReports({ currentUser }) {
    const [locationType, setLocationType] = useState('Room');
    const [title, setTitle] = useState('');
    const [commonLocation, setCommonLocation] = useState('');
    const [description, setDescription] = useState('');
    const [photoFile, setPhotoFile] = useState(null);
    const [photoPreviewUrl, setPhotoPreviewUrl] = useState('');

    const [roomLabel, setRoomLabel] = useState('');
    const [reports, setReports] = useState([]);
    const [loadingReports, setLoadingReports] = useState(false);
    const [statusFilter, setStatusFilter] = useState('All');

    const [submitting, setSubmitting] = useState(false);
    const [formError, setFormError] = useState('');
    const [formSuccess, setFormSuccess] = useState('');
    const [loadError, setLoadError] = useState('');
    const [modalPhoto, setModalPhoto] = useState(null);

    useEffect(() => {
        return () => {
            if (photoPreviewUrl) URL.revokeObjectURL(photoPreviewUrl);
        };
    }, [photoPreviewUrl]);

    async function loadStudentContextAndReports() {
        if (!currentUser?.id) return;
        setLoadingReports(true);
        setLoadError('');

        try {
            const [roomRes, reportsRes] = await Promise.all([
                fetch(`${FAULT_REPORTS_API_URL}/student-room?studentId=${currentUser.id}`),
                fetch(`${FAULT_REPORTS_API_URL}/my?studentId=${currentUser.id}`),
            ]);

            if (roomRes.ok) {
                const roomData = await roomRes.json();
                setRoomLabel(roomData.fullLabel || '');
            }

            if (!reportsRes.ok) {
                throw new Error('Nie udało się pobrać listy zgłoszeń.');
            }
            setReports(await reportsRes.json());
        } catch (err) {
            setLoadError(err.message || 'Błąd połączenia z serwerem.');
        } finally {
            setLoadingReports(false);
        }
    }

    useEffect(() => {
        loadStudentContextAndReports();
    }, [currentUser?.id]);

    function handlePhotoSelect(file) {
        const validationError = validatePhotoFile(file);
        if (validationError) {
            setFormError(validationError);
            return;
        }
        if (photoPreviewUrl) URL.revokeObjectURL(photoPreviewUrl);
        setFormError('');
        setPhotoFile(file);
        setPhotoPreviewUrl(URL.createObjectURL(file));
    }

    function handleClearPhoto() {
        if (photoPreviewUrl) URL.revokeObjectURL(photoPreviewUrl);
        setPhotoFile(null);
        setPhotoPreviewUrl('');
    }

    function validateBeforeSubmit() {
        if (!description.trim()) {
            return 'Uzupełnij opis problemu, aby personel wiedział, co wymaga naprawy.';
        }
        if (locationType === 'CommonArea' && !commonLocation.trim()) {
            return 'Podaj miejsce awarii w przestrzeni wspólnej (np. kuchnia, korytarz, piętro).';
        }
        return null;
    }

    async function handleSubmit(e) {
        e.preventDefault();
        setFormError('');
        setFormSuccess('');

        const clientError = validateBeforeSubmit();
        if (clientError) {
            setFormError(clientError);
            return;
        }

        const formData = new FormData();
        formData.append('studentId', String(currentUser.id));
        formData.append('locationType', locationType);
        if (title.trim()) formData.append('title', title.trim());
        if (locationType === 'CommonArea') formData.append('location', commonLocation.trim());
        formData.append('description', description.trim());
        if (photoFile) formData.append('photo', photoFile);

        setSubmitting(true);
        try {
            const res = await fetch(FAULT_REPORTS_API_URL, {
                method: 'POST',
                body: formData,
            });
            const data = await res.json().catch(() => null);
            if (!res.ok) {
                throw new Error(data?.message || 'Nie udało się wysłać zgłoszenia usterki.');
            }

            setFormSuccess(data?.message || 'Zgłoszenie zostało wysłane do personelu technicznego.');
            setTitle('');
            setCommonLocation('');
            setDescription('');
            handleClearPhoto();
            await loadStudentContextAndReports();
        } catch (err) {
            setFormError(err.message || 'Wystąpił błąd podczas zapisywania zgłoszenia.');
        } finally {
            setSubmitting(false);
        }
    }

    const filteredReports =
        statusFilter === 'All' ? reports : reports.filter((r) => r.status === statusFilter);

    return (
        <>
            <div className="page-heading">
                <div>
                    <h1>Zgłoszenia usterek</h1>
                    <p>
                        Zgłoś awarię w pokoju lub przestrzeni wspólnej w pełni cyfrowo — bez
                        dzwonienia i chodzenia do administracji.
                    </p>
                </div>
            </div>

            <div className="content-grid fault-layout-grid">
                <section className="panel form-panel">
                    <div className="panel-heading">
                        <div>
                            <h2>Nowe zgłoszenie usterki</h2>
                            <p>
                                Zgłoszenie trafi bezpośrednio do kolejki personelu technicznego.
                            </p>
                        </div>
                        <Wrench size={24} />
                    </div>

                    <form onSubmit={handleSubmit}>
                        <label>Gdzie wystąpiła usterka?</label>
                        <div className="choice-row">
                            <button
                                type="button"
                                className={`choice ${locationType === 'Room' ? 'active' : ''}`}
                                onClick={() => {
                                    setLocationType('Room');
                                    setFormError('');
                                }}
                            >
                                <DoorOpen size={17} /> Mój pokój
                            </button>
                            <button
                                type="button"
                                className={`choice ${locationType === 'CommonArea' ? 'active' : ''}`}
                                onClick={() => {
                                    setLocationType('CommonArea');
                                    setFormError('');
                                }}
                            >
                                <Building2 size={17} /> Przestrzeń wspólna
                            </button>
                        </div>

                        {locationType === 'Room' ? (
                            <div className="fault-auto-room-box">
                                <MapPin size={16} />
                                <div>
                                    <strong>Automatycznie przypisana lokalizacja</strong>
                                    <span>
                                        {roomLabel ||
                                            `Pokój #${currentUser?.roomId || 'przypisany'}`}
                                    </span>
                                </div>
                            </div>
                        ) : (
                            <div className="fault-common-area-block">
                                <label htmlFor="repair-location">Lokalizacja przestrzeni wspólnej *</label>
                                <div className="fault-preset-chips">
                                    {COMMON_AREA_PRESETS.map((preset) => (
                                        <button
                                            key={preset}
                                            type="button"
                                            className={`login-chip ${commonLocation === preset ? 'chip-selected' : ''}`}
                                            onClick={() => setCommonLocation(preset)}
                                        >
                                            {preset}
                                        </button>
                                    ))}
                                </div>
                                <input
                                    id="repair-location"
                                    value={commonLocation}
                                    onChange={(e) => setCommonLocation(e.target.value)}
                                    placeholder="Np. Kuchnia wspólna, piętro 2"
                                    maxLength={200}
                                />
                            </div>
                        )}

                        <label htmlFor="repair-title">Tytuł zgłoszenia (opcjonalnie)</label>
                        <input
                            id="repair-title"
                            value={title}
                            onChange={(e) => setTitle(e.target.value)}
                            placeholder="Np. Cieknący kran lub niedziałająca lampa"
                            maxLength={200}
                        />

                        <label htmlFor="repair-description">Opis problemu *</label>
                        <textarea
                            id="repair-description"
                            rows="5"
                            value={description}
                            onChange={(e) => setDescription(e.target.value)}
                            placeholder="Opisz dokładnie, co się stało i od kiedy występuje problem..."
                            maxLength={2000}
                        />

                        <PhotoUploadField
                            photoFile={photoFile}
                            previewUrl={photoPreviewUrl}
                            onFileSelect={handlePhotoSelect}
                            onClear={handleClearPhoto}
                        />

                        {formError && (
                            <div className="login-error-alert fault-alert-spacing">
                                <AlertCircle size={16} /> {formError}
                            </div>
                        )}

                        {formSuccess && (
                            <div className="fault-success-alert fault-alert-spacing">
                                <CheckCircle2 size={16} /> {formSuccess}
                            </div>
                        )}

                        <button
                            type="submit"
                            className="primary-button full-button"
                            disabled={submitting}
                        >
                            <Send size={17} />
                            {submitting ? 'Wysyłanie zgłoszenia...' : 'Wyślij zgłoszenie cyfrowo'}
                        </button>
                    </form>
                </section>

                <section className="panel">
                    <div className="panel-heading">
                        <div>
                            <h2>Moje zgłoszenia i status naprawy</h2>
                            <p>Śledź postęp prac personelu technicznego na bieżąco.</p>
                        </div>
                        <button
                            type="button"
                            className="text-button"
                            onClick={loadStudentContextAndReports}
                            disabled={loadingReports}
                        >
                            <RefreshCw size={15} /> Odśwież
                        </button>
                    </div>

                    <div className="fault-filter-pills">
                        {STATUS_FILTER_OPTIONS.map((opt) => (
                            <button
                                key={opt.id}
                                type="button"
                                className={`fault-filter-pill ${statusFilter === opt.id ? 'active' : ''}`}
                                onClick={() => setStatusFilter(opt.id)}
                            >
                                {opt.label}
                            </button>
                        ))}
                    </div>

                    {loadError && <div className="login-error-alert">{loadError}</div>}
                    {loadingReports && <p className="slots-message">Pobieranie Twoich zgłoszeń...</p>}

                    {!loadingReports && !loadError && filteredReports.length === 0 && (
                        <div className="empty-state">
                            <div className="empty-icon">
                                <Wrench size={28} />
                            </div>
                            <h3>Brak zgłoszeń w tej kategorii</h3>
                            <p>
                                Gdy wyślesz zgłoszenie usterki, pojawi się ono tutaj wraz z
                                aktualnym statusem naprawy.
                            </p>
                        </div>
                    )}

                    {!loadingReports && filteredReports.length > 0 && (
                        <div className="fault-cards-list">
                            {filteredReports.map((report) => (
                                <FaultReportCard
                                    key={report.id}
                                    report={report}
                                    onOpenPhoto={(src, imgTitle) =>
                                        setModalPhoto({ src, title: imgTitle })
                                    }
                                />
                            ))}
                        </div>
                    )}
                </section>
            </div>

            <FaultPhotoModal
                photoSrc={modalPhoto?.src}
                title={modalPhoto?.title}
                onClose={() => setModalPhoto(null)}
            />
        </>
    );
}
