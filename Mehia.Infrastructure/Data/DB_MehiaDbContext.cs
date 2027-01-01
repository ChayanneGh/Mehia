using System;
using System.Collections.Generic;
using Mehia.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Infrastructure.Data;

public partial class DB_MehiaDbContext : DbContext
{
    public DB_MehiaDbContext(DbContextOptions<DB_MehiaDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Catalogoproducto> Catalogoproductos { get; set; }

    public virtual DbSet<Cierresfiscale> Cierresfiscales { get; set; }

    public virtual DbSet<Cliente> Clientes { get; set; }

    public virtual DbSet<Compramaterial> Compramaterials { get; set; }

    public virtual DbSet<Cotizacione> Cotizaciones { get; set; }

    public virtual DbSet<Detallecompra> Detallecompras { get; set; }

    public virtual DbSet<Factura> Facturas { get; set; }

    public virtual DbSet<Materiale> Materiales { get; set; }

    public virtual DbSet<Pago> Pagos { get; set; }

    public virtual DbSet<Pedido> Pedidos { get; set; }

    public virtual DbSet<Pedidoavance> Pedidoavances { get; set; }

    public virtual DbSet<Pedidomateriale> Pedidomateriales { get; set; }

    public virtual DbSet<Proveedore> Proveedores { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Tipostrabajo> Tipostrabajos { get; set; }

    public virtual DbSet<Usuario> Usuarios { get; set; }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Catalogoproducto>(entity =>
        {
            entity.HasKey(e => e.IdProducto).HasName("catalogoproductos_pkey");

            entity.ToTable("catalogoproductos");

            entity.Property(e => e.IdProducto)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_producto");
            entity.Property(e => e.Descripcion).HasColumnName("descripcion");
            entity.Property(e => e.IdTipotrabajo).HasColumnName("id_tipotrabajo");
            entity.Property(e => e.Imagenurl)
                .HasMaxLength(500)
                .HasColumnName("imagenurl");
            entity.Property(e => e.Nombre)
                .HasMaxLength(150)
                .HasColumnName("nombre");
            entity.Property(e => e.Preciobaseestimado)
                .HasPrecision(18, 2)
                .HasColumnName("preciobaseestimado");
            entity.Property(e => e.Tiempoestimadodias).HasColumnName("tiempoestimadodias");
            entity.Property(e => e.Visibleenweb)
                .HasDefaultValue(true)
                .HasColumnName("visibleenweb");

            entity.HasOne(d => d.IdTipotrabajoNavigation).WithMany(p => p.Catalogoproductos)
                .HasForeignKey(d => d.IdTipotrabajo)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("catalogoproductos_id_tipotrabajo_fkey");
        });

        modelBuilder.Entity<Cierresfiscale>(entity =>
        {
            entity.HasKey(e => e.IdCierre).HasName("cierresfiscales_pkey");

            entity.ToTable("cierresfiscales");

            entity.Property(e => e.IdCierre)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_cierre");
            entity.Property(e => e.Cantidadfacturasemitidas).HasColumnName("cantidadfacturasemitidas");
            entity.Property(e => e.Fechafinperiodo)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechafinperiodo");
            entity.Property(e => e.Fechageneracioncierre)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechageneracioncierre");
            entity.Property(e => e.Fechainicioperiodo)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechainicioperiodo");
            entity.Property(e => e.IdUsuariocierre).HasColumnName("id_usuariocierre");
            entity.Property(e => e.Observaciones)
                .HasMaxLength(500)
                .HasColumnName("observaciones");
            entity.Property(e => e.Totalcobradoefectivo)
                .HasPrecision(18, 2)
                .HasColumnName("totalcobradoefectivo");
            entity.Property(e => e.Totalcobradotransferenciatarjeta)
                .HasPrecision(18, 2)
                .HasColumnName("totalcobradotransferenciatarjeta");
            entity.Property(e => e.Totalfacturado)
                .HasPrecision(18, 2)
                .HasColumnName("totalfacturado");
            entity.Property(e => e.Totalitbis)
                .HasPrecision(18, 2)
                .HasColumnName("totalitbis");
            entity.Property(e => e.Anulado)
                .HasDefaultValue(false)
                .HasColumnName("anulado");
            entity.Property(e => e.Fechaanulacion)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechaanulacion");
            entity.Property(e => e.Motivoanulacion)
                .HasMaxLength(500)
                .HasColumnName("motivoanulacion");
            entity.Property(e => e.Esajuste)
                .HasDefaultValue(false)
                .HasColumnName("esajuste");
            entity.Property(e => e.IdCierreRelacionado).HasColumnName("id_cierre_relacionado");

            entity.HasOne(d => d.IdUsuariocierreNavigation).WithMany(p => p.Cierresfiscales)
                .HasForeignKey(d => d.IdUsuariocierre)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("cierresfiscales_id_usuariocierre_fkey");
        });

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasKey(e => e.IdCliente).HasName("clientes_pkey");

            entity.ToTable("clientes");

            entity.Property(e => e.IdCliente)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_cliente");
            entity.Property(e => e.Direccion)
                .HasMaxLength(300)
                .HasColumnName("direccion");
            entity.Property(e => e.Documentoidentidad)
                .HasMaxLength(30)
                .HasColumnName("documentoidentidad");
            entity.Property(e => e.Email)
                .HasMaxLength(150)
                .HasColumnName("email");
            entity.Property(e => e.Fecharegistro)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecharegistro");
            entity.Property(e => e.IdUsuario).HasColumnName("id_usuario");
            entity.Property(e => e.Nombrecompleto)
                .HasMaxLength(150)
                .HasColumnName("nombrecompleto");
            entity.Property(e => e.Telefono)
                .HasMaxLength(20)
                .HasColumnName("telefono");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.Clientes)
                .HasForeignKey(d => d.IdUsuario)
                .HasConstraintName("clientes_id_usuario_fkey");
        });

        modelBuilder.Entity<Compramaterial>(entity =>
        {
            entity.HasKey(e => e.IdCompra).HasName("compramaterial_pkey");

            entity.ToTable("compramaterial");

            entity.Property(e => e.IdCompra)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_compra");
            entity.Property(e => e.Fechacompra)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechacompra");
            entity.Property(e => e.IdProveedor).HasColumnName("id_proveedor");
            entity.Property(e => e.IdUsuarioregistro).HasColumnName("id_usuarioregistro");
            entity.Property(e => e.Numerofacturaproveedor)
                .HasMaxLength(50)
                .HasColumnName("numerofacturaproveedor");
            entity.Property(e => e.Observaciones)
                .HasMaxLength(500)
                .HasColumnName("observaciones");
            entity.Property(e => e.Totalcompra)
                .HasPrecision(18, 2)
                .HasColumnName("totalcompra");

            entity.HasOne(d => d.IdProveedorNavigation).WithMany(p => p.Compramaterials)
                .HasForeignKey(d => d.IdProveedor)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("compramaterial_id_proveedor_fkey");

            entity.HasOne(d => d.IdUsuarioregistroNavigation).WithMany(p => p.Compramaterials)
                .HasForeignKey(d => d.IdUsuarioregistro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("compramaterial_id_usuarioregistro_fkey");
        });

        modelBuilder.Entity<Cotizacione>(entity =>
        {
            entity.HasKey(e => e.IdCotizacion).HasName("cotizaciones_pkey");

            entity.ToTable("cotizaciones");

            entity.Property(e => e.IdCotizacion)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_cotizacion");
            entity.Property(e => e.Costomanoobraestimado)
                .HasPrecision(18, 2)
                .HasColumnName("costomanoobraestimado");
            entity.Property(e => e.Costomaterialesestimado)
                .HasPrecision(18, 2)
                .HasColumnName("costomaterialesestimado");
            entity.Property(e => e.Costoriesgo)
                .HasPrecision(18, 2)
                .HasColumnName("costoriesgo");
            entity.Property(e => e.Descripcionsolicitud).HasColumnName("descripcionsolicitud");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValueSql("'Pendiente'::character varying")
                .HasColumnName("estado");
            entity.Property(e => e.Fechacotizacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechacotizacion");
            entity.Property(e => e.Fechavencimiento)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechavencimiento");
            entity.Property(e => e.Fueeditadomanualmente).HasColumnName("fueeditadomanualmente");
            entity.Property(e => e.IdCliente).HasColumnName("id_cliente");
            entity.Property(e => e.IdProducto).HasColumnName("id_producto");
            entity.Property(e => e.IdTipotrabajo).HasColumnName("id_tipotrabajo");
            entity.Property(e => e.Notaajustemanual)
                .HasMaxLength(500)
                .HasColumnName("notaajustemanual");
            entity.Property(e => e.Origen)
                .HasMaxLength(20)
                .HasColumnName("origen");
            entity.Property(e => e.Porcentajedesperdicioaplicado)
                .HasPrecision(5, 2)
                .HasColumnName("porcentajedesperdicioaplicado");
            entity.Property(e => e.Porcentajemargenaplicado)
                .HasPrecision(5, 2)
                .HasColumnName("porcentajemargenaplicado");
            entity.Property(e => e.Totalcotizado)
                .HasPrecision(18, 2)
                .HasColumnName("totalcotizado");

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.Cotizaciones)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("cotizaciones_id_cliente_fkey");

            entity.HasOne(d => d.IdProductoNavigation).WithMany(p => p.Cotizaciones)
                .HasForeignKey(d => d.IdProducto)
                .HasConstraintName("cotizaciones_id_producto_fkey");

            entity.HasOne(d => d.IdTipotrabajoNavigation).WithMany(p => p.Cotizaciones)
                .HasForeignKey(d => d.IdTipotrabajo)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("cotizaciones_id_tipotrabajo_fkey");
        });

        modelBuilder.Entity<Detallecompra>(entity =>
        {
            entity.HasKey(e => e.IdDetalle).HasName("detallecompra_pkey");

            entity.ToTable("detallecompra");

            entity.Property(e => e.IdDetalle)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_detalle");
            entity.Property(e => e.Cantidad)
                .HasPrecision(18, 4)
                .HasColumnName("cantidad");
            entity.Property(e => e.Costounitario)
                .HasPrecision(18, 2)
                .HasColumnName("costounitario");
            entity.Property(e => e.IdCompra).HasColumnName("id_compra");
            entity.Property(e => e.IdMaterial).HasColumnName("id_material");
            entity.Property(e => e.Subtotal)
                .HasPrecision(18, 2)
                .HasComputedColumnSql("(cantidad * costounitario)", true)
                .HasColumnName("subtotal");

            entity.HasOne(d => d.IdCompraNavigation).WithMany(p => p.Detallecompras)
                .HasForeignKey(d => d.IdCompra)
                .HasConstraintName("detallecompra_id_compra_fkey");

            entity.HasOne(d => d.IdMaterialNavigation).WithMany(p => p.Detallecompras)
                .HasForeignKey(d => d.IdMaterial)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("detallecompra_id_material_fkey");
        });

        modelBuilder.Entity<Factura>(entity =>
        {
            entity.HasKey(e => e.IdFactura).HasName("facturas_pkey");

            entity.ToTable("facturas");

            entity.HasIndex(e => e.Numerofactura, "facturas_numerofactura_key").IsUnique();

            entity.Property(e => e.IdFactura)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_factura");
            entity.Property(e => e.Estadopago)
                .HasMaxLength(20)
                .HasDefaultValueSql("'Pendiente'::character varying")
                .HasColumnName("estadopago");
            entity.Property(e => e.Fechaemision)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechaemision");
            entity.Property(e => e.IdCierre).HasColumnName("id_cierre");
            entity.Property(e => e.IdPedido).HasColumnName("id_pedido");
            entity.Property(e => e.Impuestos)
                .HasPrecision(18, 2)
                .HasColumnName("impuestos");
            entity.Property(e => e.Numerofactura)
                .HasMaxLength(30)
                .HasColumnName("numerofactura");
            entity.Property(e => e.Subtotal)
                .HasPrecision(18, 2)
                .HasColumnName("subtotal");
            entity.Property(e => e.Tipocomprobante)
                .HasMaxLength(20)
                .HasColumnName("tipocomprobante");
            entity.Property(e => e.Totalfacturado)
                .HasPrecision(18, 2)
                .HasComputedColumnSql("(subtotal + impuestos)", true)
                .HasColumnName("totalfacturado");
            entity.Property(e => e.Anulado)
                .HasDefaultValue(false)
                .HasColumnName("anulado");
            entity.Property(e => e.Fechaanulacion)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechaanulacion");
            entity.Property(e => e.Motivoanulacion)
                .HasMaxLength(500)
                .HasColumnName("motivoanulacion");

            entity.HasOne(d => d.IdCierreNavigation).WithMany(p => p.Facturas)
                .HasForeignKey(d => d.IdCierre)
                .HasConstraintName("facturas_id_cierre_fkey");

            entity.HasOne(d => d.IdPedidoNavigation).WithMany(p => p.Facturas)
                .HasForeignKey(d => d.IdPedido)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("facturas_id_pedido_fkey");
        });

        modelBuilder.Entity<Materiale>(entity =>
        {
            entity.HasKey(e => e.IdMaterial).HasName("materiales_pkey");

            entity.ToTable("materiales");

            entity.Property(e => e.IdMaterial)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_material");
            entity.Property(e => e.Costopromedio)
                .HasPrecision(18, 2)
                .HasColumnName("costopromedio");
            entity.Property(e => e.Nombre)
                .HasMaxLength(150)
                .HasColumnName("nombre");
            entity.Property(e => e.Stockactual)
                .HasPrecision(18, 4)
                .HasColumnName("stockactual");
            entity.Property(e => e.Stockminimo)
                .HasPrecision(18, 4)
                .HasColumnName("stockminimo");
            entity.Property(e => e.Tipo)
                .HasMaxLength(20)
                .HasColumnName("tipo");
            entity.Property(e => e.Unidadmedida)
                .HasMaxLength(20)
                .HasColumnName("unidadmedida");
        });

        modelBuilder.Entity<Pago>(entity =>
        {
            entity.HasKey(e => e.IdPago).HasName("pagos_pkey");

            entity.ToTable("pagos");

            entity.Property(e => e.IdPago)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_pago");
            entity.Property(e => e.Fechapago)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechapago");
            entity.Property(e => e.IdFactura).HasColumnName("id_factura");
            entity.Property(e => e.IdUsuariorecibe).HasColumnName("id_usuariorecibe");
            entity.Property(e => e.Metodopago)
                .HasMaxLength(30)
                .HasColumnName("metodopago");
            entity.Property(e => e.Monto)
                .HasPrecision(18, 2)
                .HasColumnName("monto");
            entity.Property(e => e.Referenciatransaccion)
                .HasMaxLength(100)
                .HasColumnName("referenciatransaccion");
            entity.Property(e => e.Anulado)
                .HasDefaultValue(false)
                .HasColumnName("anulado");
            entity.Property(e => e.Fechaanulacion)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechaanulacion");
            entity.Property(e => e.Motivoanulacion)
                .HasMaxLength(500)
                .HasColumnName("motivoanulacion");

            entity.HasOne(d => d.IdFacturaNavigation).WithMany(p => p.Pagos)
                .HasForeignKey(d => d.IdFactura)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("pagos_id_factura_fkey");

            entity.HasOne(d => d.IdUsuariorecibeNavigation).WithMany(p => p.Pagos)
                .HasForeignKey(d => d.IdUsuariorecibe)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("pagos_id_usuariorecibe_fkey");
        });

        modelBuilder.Entity<Pedido>(entity =>
        {
            entity.HasKey(e => e.IdPedido).HasName("pedidos_pkey");

            entity.ToTable("pedidos");

            entity.Property(e => e.IdPedido)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_pedido");
            entity.Property(e => e.Costoriesgo)
                .HasPrecision(18, 2)
                .HasColumnName("costoriesgo");
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .HasDefaultValueSql("'Cotizado'::character varying")
                .HasColumnName("estado");
            entity.Property(e => e.Fechacreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechacreacion");
            entity.Property(e => e.Fechaentregaestimada)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechaentregaestimada");
            entity.Property(e => e.Fechaentregareal)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechaentregareal");
            entity.Property(e => e.Fueeditadomanualmente).HasColumnName("fueeditadomanualmente");
            entity.Property(e => e.IdCliente).HasColumnName("id_cliente");
            entity.Property(e => e.IdCotizacion).HasColumnName("id_cotizacion");
            entity.Property(e => e.IdTipotrabajo).HasColumnName("id_tipotrabajo");
            entity.Property(e => e.Notaajustemanual)
                .HasMaxLength(500)
                .HasColumnName("notaajustemanual");
            entity.Property(e => e.Porcentajedesperdicioaplicado)
                .HasPrecision(5, 2)
                .HasColumnName("porcentajedesperdicioaplicado");
            entity.Property(e => e.Porcentajemargenaplicado)
                .HasPrecision(5, 2)
                .HasColumnName("porcentajemargenaplicado");
            entity.Property(e => e.Tipopedido)
                .HasMaxLength(20)
                .HasColumnName("tipopedido");
            entity.Property(e => e.Totalacordado)
                .HasPrecision(18, 2)
                .HasColumnName("totalacordado");

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.Pedidos)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("pedidos_id_cliente_fkey");

            entity.HasOne(d => d.IdCotizacionNavigation).WithMany(p => p.Pedidos)
                .HasForeignKey(d => d.IdCotizacion)
                .HasConstraintName("pedidos_id_cotizacion_fkey");

            entity.HasOne(d => d.IdTipotrabajoNavigation).WithMany(p => p.Pedidos)
                .HasForeignKey(d => d.IdTipotrabajo)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("pedidos_id_tipotrabajo_fkey");
        });

        modelBuilder.Entity<Pedidoavance>(entity =>
        {
            entity.HasKey(e => e.IdPedidoavance).HasName("pedidoavances_pkey");

            entity.ToTable("pedidoavances");

            entity.Property(e => e.IdPedidoavance)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_pedidoavance");
            entity.Property(e => e.Fecharegistro)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecharegistro");
            entity.Property(e => e.Fotourl)
                .HasMaxLength(500)
                .HasColumnName("fotourl");
            entity.Property(e => e.IdPedido).HasColumnName("id_pedido");
            entity.Property(e => e.IdUsuario).HasColumnName("id_usuario");
            entity.Property(e => e.Nota)
                .HasMaxLength(1000)
                .HasColumnName("nota");
            entity.Property(e => e.Porcentajeprogreso).HasColumnName("porcentajeprogreso");

            entity.HasOne(d => d.IdPedidoNavigation).WithMany(p => p.Pedidoavances)
                .HasForeignKey(d => d.IdPedido)
                .HasConstraintName("pedidoavances_id_pedido_fkey");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.Pedidoavances)
                .HasForeignKey(d => d.IdUsuario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("pedidoavances_id_usuario_fkey");
        });

        modelBuilder.Entity<Pedidomateriale>(entity =>
        {
            entity.HasKey(e => e.IdPedidomaterial).HasName("pedidomateriales_pkey");

            entity.ToTable("pedidomateriales");

            entity.Property(e => e.IdPedidomaterial)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_pedidomaterial");
            entity.Property(e => e.Cantidadestimada)
                .HasPrecision(18, 4)
                .HasColumnName("cantidadestimada");
            entity.Property(e => e.Cantidadusadareal)
                .HasPrecision(18, 4)
                .HasColumnName("cantidadusadareal");
            entity.Property(e => e.Costounitariomomento)
                .HasPrecision(18, 2)
                .HasColumnName("costounitariomomento");
            entity.Property(e => e.IdMaterial).HasColumnName("id_material");
            entity.Property(e => e.IdPedido).HasColumnName("id_pedido");

            entity.HasOne(d => d.IdMaterialNavigation).WithMany(p => p.Pedidomateriales)
                .HasForeignKey(d => d.IdMaterial)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("pedidomateriales_id_material_fkey");

            entity.HasOne(d => d.IdPedidoNavigation).WithMany(p => p.Pedidomateriales)
                .HasForeignKey(d => d.IdPedido)
                .HasConstraintName("pedidomateriales_id_pedido_fkey");
        });

        modelBuilder.Entity<Proveedore>(entity =>
        {
            entity.HasKey(e => e.IdProveedor).HasName("proveedores_pkey");

            entity.ToTable("proveedores");

            entity.Property(e => e.IdProveedor)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_proveedor");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasColumnName("activo");
            entity.Property(e => e.Contactonombre)
                .HasMaxLength(150)
                .HasColumnName("contactonombre");
            entity.Property(e => e.Direccion)
                .HasMaxLength(300)
                .HasColumnName("direccion");
            entity.Property(e => e.Email)
                .HasMaxLength(150)
                .HasColumnName("email");
            entity.Property(e => e.Nombreempresa)
                .HasMaxLength(150)
                .HasColumnName("nombreempresa");
            entity.Property(e => e.Rnc)
                .HasMaxLength(30)
                .HasColumnName("rnc");
            entity.Property(e => e.Telefono)
                .HasMaxLength(20)
                .HasColumnName("telefono");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.IdRol).HasName("roles_pkey");

            entity.ToTable("roles");

            entity.HasIndex(e => e.Nombre, "roles_nombre_key").IsUnique();

            entity.Property(e => e.IdRol)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_rol");
            entity.Property(e => e.Descripcion)
                .HasMaxLength(255)
                .HasColumnName("descripcion");
            entity.Property(e => e.Nombre)
                .HasMaxLength(50)
                .HasColumnName("nombre");
        });

        modelBuilder.Entity<Tipostrabajo>(entity =>
        {
            entity.HasKey(e => e.IdTipotrabajo).HasName("tipostrabajo_pkey");

            entity.ToTable("tipostrabajo");

            entity.HasIndex(e => e.Nombre, "tipostrabajo_nombre_key").IsUnique();

            entity.Property(e => e.IdTipotrabajo)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_tipotrabajo");
            entity.Property(e => e.Costoriesgosugerido)
                .HasPrecision(18, 2)
                .HasColumnName("costoriesgosugerido");
            entity.Property(e => e.Nivelcomplejidad).HasColumnName("nivelcomplejidad");
            entity.Property(e => e.Nombre)
                .HasMaxLength(100)
                .HasColumnName("nombre");
            entity.Property(e => e.Porcentajedesperdiciobase)
                .HasPrecision(5, 2)
                .HasColumnName("porcentajedesperdiciobase");
            entity.Property(e => e.Porcentajemargenbase)
                .HasPrecision(5, 2)
                .HasColumnName("porcentajemargenbase");
            entity.Property(e => e.Requierecostoriesgopordefecto).HasColumnName("requierecostoriesgopordefecto");
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(e => e.IdUsuario).HasName("usuarios_pkey");

            entity.ToTable("usuarios");

            entity.HasIndex(e => e.Email, "usuarios_email_key").IsUnique();

            entity.Property(e => e.IdUsuario)
                .UseIdentityAlwaysColumn()
                .HasColumnName("id_usuario");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasColumnName("activo");
            entity.Property(e => e.Email)
                .HasMaxLength(150)
                .HasColumnName("email");
            entity.Property(e => e.Fechacreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'UTC')")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fechacreacion");
            entity.Property(e => e.IdRol).HasColumnName("id_rol");
            entity.Property(e => e.Nombrecompleto)
                .HasMaxLength(150)
                .HasColumnName("nombrecompleto");
            entity.Property(e => e.Passwordhash).HasColumnName("passwordhash");
            entity.Property(e => e.Telefono)
                .HasMaxLength(20)
                .HasColumnName("telefono");

            entity.HasOne(d => d.IdRolNavigation).WithMany(p => p.Usuarios)
                .HasForeignKey(d => d.IdRol)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("usuarios_id_rol_fkey");
        });

        // En PostgreSQL, xmin (system column) actúa como token de concurrencia optimista:
        // dos transacciones editando la misma fila -> DbUpdateConcurrencyException (409)
        // en lugar de last-write-wins. El proveedor InMemory de tests no lo soporta.
        if (Database.IsNpgsql())
        {
            ConfigureXminConcurrencyTokens(modelBuilder);
        }

        OnModelCreatingPartial(modelBuilder);
    }

    private static void ConfigureXminConcurrencyTokens(ModelBuilder modelBuilder)
    {
        Type[] entities =
        [
            typeof(Catalogoproducto), typeof(Cierresfiscale), typeof(Cliente),
            typeof(Compramaterial), typeof(Cotizacione), typeof(Detallecompra),
            typeof(Factura), typeof(Materiale), typeof(Pago), typeof(Pedido),
            typeof(Pedidoavance), typeof(Pedidomateriale), typeof(Proveedore),
            typeof(Role), typeof(Tipostrabajo), typeof(Usuario)
        ];

        // Npgsql expone la columna del sistema xmin (xid) como uint; al marcarla
        // ValueGeneratedOnAddOrUpdate + IsConcurrencyToken, EF incluye xmin en el
        // WHERE de UPDATE/DELETE y lo recupera con RETURNING tras cada escritura.
        foreach (var entityType in entities)
        {
            modelBuilder.Entity(entityType)
                .Property<uint>("xmin")
                .HasColumnName("xmin")
                .ValueGeneratedOnAddOrUpdate()
                .IsConcurrencyToken();
        }
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
