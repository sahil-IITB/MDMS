import type { ReactNode } from "react";
import Button from "../../../shared/components/Button/Button";
import Modal from "../../../shared/components/Modal/Modal";
import "./enterprise.css";

export interface DetailItem {
    label: string;
    value: ReactNode;
}

interface DetailsModalProps {
    title: string;
    items: DetailItem[];
    onClose: () => void;
}

export function DetailsModal({ title, items, onClose }: DetailsModalProps) {
    return (
        <Modal isOpen onClose={onClose} title={title}>
            <dl className="ent-details">
                {items.map((item) => (
                    <div key={item.label} style={{ display: "contents" }}>
                        <dt>{item.label}</dt>
                        <dd>{item.value}</dd>
                    </div>
                ))}
            </dl>
            <div className="ent-modal-actions">
                <Button variant="secondary" onClick={onClose}>
                    Close
                </Button>
            </div>
        </Modal>
    );
}
