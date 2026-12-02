import { Directive, Input, TemplateRef, ViewContainerRef, effect, inject, signal } from '@angular/core';
import { Permission } from '../permissions';
import { AuthService } from './auth.service';

/** Renders its content only for users holding the permission: `*appCan="Permissions.financeWrite"`. */
@Directive({ selector: '[appCan]', standalone: true })
export class HasPermissionDirective {
  private readonly auth = inject(AuthService);
  private readonly template = inject(TemplateRef<unknown>);
  private readonly container = inject(ViewContainerRef);
  private readonly permission = signal<Permission | null>(null);

  @Input({ required: true }) set appCan(permission: Permission) {
    this.permission.set(permission);
  }

  constructor() {
    effect(() => {
      const permission = this.permission();
      this.container.clear();
      if (permission && this.auth.can(permission)) {
        this.container.createEmbeddedView(this.template);
      }
    });
  }
}
