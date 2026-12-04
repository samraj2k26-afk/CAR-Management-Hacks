export type ApproverCarPriority = 'High' | 'Medium' | 'Low';

export interface VerificationCar {
  id: string;
  issueTitle: string;
  priority: ApproverCarPriority;
  status: 'Verification';
  dueDate: string;
}

export interface ApproverDashboardData {
  summary: {
    awaitingVerification: number;
    overdueReviews: number;
    closed: number;
  };
  verificationQueue: VerificationCar[];
  isPreview?: boolean;
}
