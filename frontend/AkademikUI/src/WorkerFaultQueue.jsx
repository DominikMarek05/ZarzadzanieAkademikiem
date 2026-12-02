import { useState, useEffect } from 'react';
import {
    Wrench,
    RefreshCw,
    MapPin,
    User,
    Image as ImageIcon,
    Save,
    CheckCircle2,
    AlertCircle,
} from 'lucide-react';
import { FaultPhotoModal } from './FaultReports';
import {
    FAULT_REPORTS_API_URL,
    STATUS_FILTER_OPTIONS,
    buildPhotoSrc,
    getStatusMeta,
} from './faultReportHelpers';

const WORKER_STATUS_OPTIONS = [
    { value: 'Pending', label: 'Oczekujące' },
    { value: 'InProgress', label: 'W trakcie naprawy' },
    { value: 'Resolved', label: 'Naprawione' },
    { value: 'Rejected', label: 'Odrzucone' },
];

function QueueSummaryCards({ summary }) {
    const cards = [
        { label: 'Wszystkie zgłoszenia', value: summary.total, tone: 'neutral' },
        { label: 'Oczekujące', value: summary.pending, tone: 'pending' },
        { label: 'W trakcie naprawy', value: summary.inProgress, tone: 'progress' },
        { label: 'Naprawione', value: summary.resolved, tone: 'resolved' },
    ];

    return (
        <div className="queue-kpi-grid">
            {cards.map((card) => (
                <div key={card.label} className={`queue-kpi-card ${card.tone}`}>
                    <span>{card.label}</span>
                    <strong>{card.value}</strong>
                </div>
            ))}
        </div>
    );
}

function QueueTicketCard({ item, workerId, onUpdated, onOpenPhoto }) {
    const [selectedStatus, setSelectedStatus] = useState(item.status);
    const [staffNote, setStaffNote] = useState(item.staffNote || '');
    const [saving, setSaving] = useState(false);
    const [feedback, setFeedback] = useState(null);

    const meta = getStatusMeta(item.status);
    const photoSrc = buildPhotoSrc(item.photoUrl);
    const locationBadge = item.locationType === 'Room' ? 'Pokój' : 'Przestrzeń wspólna';

    async function handleSave(e) {
        e.preventDefault();
        setSaving(true);
        setFeedback(null);

        try {
            const res = await fetch(`${FAULT_REPORTS_API_URL}/${item.id}/status`, {
                method: 'PATCH',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    workerId,
                    status: selectedStatus,
                    staffNote: staffNote.trim() || null,
                }),
            });

            const data = await res.json().catch(() => null);
            if (!res.ok) {
                throw new Error(data?.message || 'Nie udało się zaktualizować zgłoszenia.');
            }

            setFeedback({ type: 'success', text: data?.message || 'Zapisano zmiany.' });
            await onUpdated();
        } catch (err) {
            setFeedback({ type: 'error', text: err.message || 'Błąd zapisu.' });
        } finally {
            setSaving(false);
        }
    }

    return (
        <article className="fault-card queue-ticket-card">
            <div className="fault-card-top">
                <div className="fault-card-id-group">
                    <span className="fault-case-id">Zgłoszenie #{item.id}</span>
                    <span className="fault-location-tag">{locationBadge}</span>
                </div>
                <span className={`fault-status-badge ${meta.badgeClass}`}>{meta.label}</span>
            </div>

            <h3 className="fault-card-title">{item.title || 'Zgłoszenie usterki technicznej'}</h3>

            <div className="fault-card-meta">
                <span>
                    <User size={13} /> {item.studentName} (#{item.studentNumber})
                </span>
                <span>
                    <MapPin size={13} /> {item.location || item.studentRoom || 'Brak lokalizacji'}
                </span>
                <span>Data: {item.submissionDate}</span>
            </div>

            <p className="fault-card-description">{item.description}</p>

            {photoSrc && (
                <button
                    type="button"
                    className="fault-photo-chip"
                    onClick={() => onOpenPhoto(photoSrc, item.title || `Zgłoszenie #${item.id}`)}
                >
                    <ImageIcon size={15} /> Podgląd załączonego zdjęcia
                </button>
            )}

            <form className="queue-action-form" onSubmit={handleSave}>
                <div className="queue-action-row">
                    <div className="queue-action-field">
                        <label htmlFor={`status-${item.id}`}>Status naprawy</label>
                        <select
                            id={`status-${item.id}`}
                            value={selectedStatus}
                            onChange={(e) => setSelectedStatus(e.target.value)}
                        >
                            {WORKER_STATUS_OPTIONS.map((opt) => (
                                <option key={opt.value} value={opt.value}>
                                    {opt.label}
                                </option>
                            ))}
                        </select>
                    </div>

                    <div className="queue-action-field queue-note-field">
                        <label htmlFor={`note-${item.id}`}>Komentarz serwisu (widoczny dla studenta)</label>
                        <input
                            id={`note-${item.id}`}
                            type="text"
                            value={staffNote}
                            onChange={(e) => setStaffNote(e.target.value)}
                            placeholder="Np. Technik zaplanowany na jutro o 10:00"
                            maxLength={1000}
                        />
                    </div>

                    <button type="submit" className="primary-button queue-save-btn" disabled={saving}>
                        <Save size={15} /> {saving ? 'Zapis...' : 'Zapisz'}
                    </button>
                </div>

                {feedback && (
                    <div
                        className={
                            feedback.type === 'success'
                                ? 'fault-success-alert fault-alert-spacing'
                                : 'login-error-alert fault-alert-spacing'
                        }
                    >
                        {feedback.type === 'success' ? (
                            <CheckCircle2 size={15} />
                        ) : (
                            <AlertCircle size={15} />
                        )}
                        {feedback.text}
                    </div>
                )}
            </form>
        </article>
    );
}

export function WorkerFaultQueue({ currentWorker }) {
    const [summary, setSummary] = useState({
        total: 0,
        pending: 0,
        inProgress: 0,
        resolved: 0,
        rejected: 0,
    });
    const [items, setItems] = useState([]);
    const [statusFilter, setStatusFilter] = useState('All');
    const [locationFilter, setLocationFilter] = useState('All');
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState('');
    const [modalPhoto, setModalPhoto] = useState(null);

    async function loadQueue() {
        setLoading(true);
        setError('');

        try {
            const params = new URLSearchParams();
            if (statusFilter !== 'All') params.append('status', statusFilter);
            if (locationFilter !== 'All') params.append('locationType', locationFilter);

            const res = await fetch(`${FAULT_REPORTS_API_URL}/queue?${params.toString()}`);
            const data = await res.json().catch(() => null);
            if (!res.ok) {
                throw new Error(data?.message || 'Nie udało się pobrać kolejki zgłoszeń.');
            }

            setSummary(data.summary);
            setItems(data.items || []);
        } catch (err) {
            setError(err.message || 'Błąd połączenia z serwerem.');
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        loadQueue();
    }, [statusFilter, locationFilter]);

    return (
        <>
            <div className="page-heading">
                <div>
                    <h1>Kolejka personelu technicznego</h1>
                    <p>
                        Obsługa zgłoszeń usterek przesłanych przez mieszkańców ({currentWorker?.name}
                        , {currentWorker?.jobPosition}).
                    </p>
                </div>
                <button
                    type="button"
                    className="text-button"
                    onClick={loadQueue}
                    disabled={loading}
                >
                    <RefreshCw size={15} /> Odśwież kolejkę
                </button>
            </div>

            <QueueSummaryCards summary={summary} />

            <section className="panel">
                <div className="panel-heading">
                    <div>
                        <h2>Zgłoszenia do obsługi</h2>
                        <p>Zmieniaj statusy napraw i dodawaj komunikaty dla studentów.</p>
                    </div>
                    <Wrench size={24} />
                </div>

                <div className="queue-filters-bar">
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

                    <select
                        className="queue-location-select"
                        value={locationFilter}
                        onChange={(e) => setLocationFilter(e.target.value)}
                        aria-label="Filtr lokalizacji"
                    >
                        <option value="All">Wszystkie lokalizacje</option>
                        <option value="Room">Pokoje mieszkalne</option>
                        <option value="CommonArea">Przestrzenie wspólne</option>
                    </select>
                </div>

                {error && <div className="login-error-alert">{error}</div>}
                {loading && <p className="slots-message">Ładowanie kolejki zgłoszeń...</p>}

                {!loading && !error && items.length === 0 && (
                    <div className="empty-state">
                        <div className="empty-icon">
                            <Wrench size={28} />
                        </div>
                        <h3>Brak zgłoszeń dla wybranych filtrów</h3>
                        <p>Wszystkie zgłoszenia w tym widoku zostały obsłużone lub brak wpisów.</p>
                    </div>
                )}

                {!loading && items.length > 0 && (
                    <div className="fault-cards-list">
                        {items.map((item) => (
                            <QueueTicketCard
                                key={`${item.id}-${item.status}-${item.staffNote || ''}`}
                                item={item}
                                workerId={currentWorker.id}
                                onUpdated={loadQueue}
                                onOpenPhoto={(src, imgTitle) =>
                                    setModalPhoto({ src, title: imgTitle })
                                }
                            />
                        ))}
                    </div>
                )}
            </section>

            <FaultPhotoModal
                photoSrc={modalPhoto?.src}
                title={modalPhoto?.title}
                onClose={() => setModalPhoto(null)}
            />
        </>
    );
}
