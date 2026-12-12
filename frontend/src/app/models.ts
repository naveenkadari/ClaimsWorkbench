export type ClaimStatus =
  | 'Submitted' | 'UnderReview' | 'Approved' | 'Rejected' | 'Settled' | 'Closed';

export type ClaimType = 'Motor' | 'Property';

export type DeliveryStatus = 'Sent' | 'Failed';

export interface ClaimSummary {
  claimNumber: string;
  status: ClaimStatus;
  type: ClaimType;
  market: string;
  adjuster: string;
  claimantName: string;
  estimatedAmount: number;
  paidAmount: number;
  outstandingExposure: number;
  exceedsPolicyLimit: boolean;
  isOpen: boolean;
  updatedAt: string;
}

export interface ClaimDocument {
  fileName: string;
  description: string;
  addedAt: string;
}

export interface RepairerMessage {
  repairer: string;
  text: string;
  delivery: DeliveryStatus;
  at: string;
}

export interface ClaimEvent {
  at: string;
  description: string;
}

export interface ClaimDetail {
  claimNumber: string;
  status: ClaimStatus;
  type: ClaimType;
  market: string;
  policyNumber: string;
  policyLimit: number;
  adjuster: string;
  claimantName: string;
  claimantPhone: string;
  description: string;
  estimatedAmount: number;
  payableAmount: number;
  paidAmount: number;
  outstandingExposure: number;
  exceedsPolicyLimit: boolean;
  isOpen: boolean;
  version: number;
  createdAt: string;
  updatedAt: string;
  allowedNextStatuses: ClaimStatus[];
  documents: ClaimDocument[];
  messages: RepairerMessage[];
  events: ClaimEvent[];
}

export interface Exposure {
  openClaims: number;
  totalExposure: number;
  byMarket: Record<string, number>;
  byAdjuster: Record<string, number>;
  overLimitClaims: ClaimSummary[];
}

export interface Policy {
  policyNumber: string;
  holderName: string;
  market: string;
  coverageLimit: number;
}

export interface CreateClaimRequest {
  policyNumber: string;
  claimantName: string;
  claimantPhone?: string;
  type: ClaimType;
  description: string;
  estimatedAmount: number;
  adjuster?: string;
}