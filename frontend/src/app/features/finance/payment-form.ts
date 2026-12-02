import { PaymentMethod } from '../../core/models/enums';
import { PaymentRequest } from '../../core/models/models';
import { today } from '../../shared/formatting';

/** A full payment of the outstanding amount, by bank transfer, dated today. */
export function fullPayment(outstanding: number, currency: string, reference: string): PaymentRequest {
  return { amount: outstanding, currency, method: PaymentMethod.BankTransfer, paidOn: today(), reference };
}
