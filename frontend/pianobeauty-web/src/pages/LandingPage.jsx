import { ArrowDown, ArrowRight, Box, ClipboardCheck, FileText, Music2, PackageCheck, ShieldCheck, Truck, Wrench } from 'lucide-react';
import { Link } from 'react-router-dom';
import { hasSession } from '../api/authService';
import pianoImage from '../assets/images/piano-background.png';
import './LandingPage.css';

const capabilities = [
  { icon: Box, title: 'Kho đàn trong tầm nhìn', description: 'Tra cứu từng cây đàn theo serial, model và tình trạng. Theo dõi vị trí cùng lịch sử dịch chuyển trong kho.' },
  { icon: FileText, title: 'Nhập hàng có đối chiếu', description: 'Quản lý Sales Contract, Commercial Invoice và hàng thực nhận. Đọc PDF, rà soát dữ liệu và xử lý hàng thiếu.' },
  { icon: Wrench, title: 'Sửa chữa có kết nối', description: 'Phân công kỹ thuật viên, theo dõi tiến độ và linh kiện sử dụng. Lưu lại kết quả trên hành trình của từng cây đàn.' },
  { icon: Truck, title: 'Giao hàng có theo dõi', description: 'Kết nối đơn xuất, bàn giao và giao hàng. Tiếp nối công việc bảo hành, nhận hàng trả và chăm sóc sau bán.' },
];

const workflow = [
  { icon: FileText, title: 'Tiếp nhận chứng từ', description: 'Đối chiếu hợp đồng, hóa đơn và số lượng thực nhận.' },
  { icon: PackageCheck, title: 'Ghi nhận vào kho', description: 'Xác định vị trí, tình trạng và thông tin từng cây đàn.' },
  { icon: Wrench, title: 'Chuẩn bị & hoàn thiện', description: 'Phân công sửa chữa, kiểm tra và chuẩn bị bàn giao.' },
  { icon: ClipboardCheck, title: 'Giao hàng & hậu mãi', description: 'Theo dõi giao nhận, bảo hành và các yêu cầu sau bán.' },
];

export default function LandingPage() {
  const entryLabel = hasSession() ? 'Vào ứng dụng' : 'Đăng nhập';

  return (
    <div className="pmims-landing">
      <a className="landing-skip" href="#landing-main">Đến nội dung chính</a>
      <header className="landing-header">
        <Link className="landing-brand" to="/" aria-label="PMIMS — Trang chủ">
          <span className="landing-brand-icon"><Music2 size={23} aria-hidden="true" /></span>
          <span>PIANOBEAUTY<span className="landing-brand-subtitle">PMIMS · Quản lý vận hành</span></span>
        </Link>
        <nav className="landing-nav" aria-label="Điều hướng trang giới thiệu">
          <a className="landing-nav-section" href="#chuc-nang">Chức năng</a>
          <a className="landing-nav-section" href="#quy-trinh">Quy trình</a>
          <Link className="landing-entry" to="/login">{entryLabel}<ArrowRight size={17} aria-hidden="true" /></Link>
        </nav>
      </header>

      <main id="landing-main">
        <section className="landing-hero" aria-labelledby="landing-title">
          <div className="landing-hero-copy">
            <p className="landing-eyebrow">HỆ THỐNG QUẢN LÝ PIANOBEAUTY</p>
            <h1 id="landing-title">Từng cây đàn.<br />Trọn hành trình.</h1>
            <p className="landing-hero-description">Kết nối kho đàn, nhập hàng, sửa chữa và giao nhận trong một không gian làm việc chung.</p>
            <div className="landing-hero-actions">
              <Link className="landing-button" to="/login">{entryLabel}<ArrowRight size={19} aria-hidden="true" /></Link>
              <a className="landing-explore" href="#chuc-nang">Khám phá chức năng<ArrowDown size={16} aria-hidden="true" /></a>
            </div>
            <p className="landing-internal"><ShieldCheck size={17} aria-hidden="true" />Không gian dành cho đội ngũ PianoBeauty</p>
          </div>
          <div className="landing-hero-visual">
            <img src={pianoImage} alt="Đàn grand piano bên cửa sổ trong ánh chiều" fetchPriority="high" />
            <div className="landing-image-caption"><span>PIANOBEAUTY</span><p>Chăm chút từng phím đàn.<br />Chỉn chu từng công việc.</p></div>
          </div>
        </section>

        <section className="landing-capabilities landing-section" id="chuc-nang" aria-labelledby="capabilities-title">
          <div className="landing-section-heading">
            <div><p className="landing-eyebrow">CÔNG VIỆC HẰNG NGÀY</p><h2 id="capabilities-title">Một nơi làm việc.<br />Nhiều kết nối hơn.</h2></div>
            <p>Từ thông tin từng cây đàn đến công việc của cả đội ngũ, dữ liệu được nối liền qua từng bước vận hành.</p>
          </div>
          <div className="landing-capability-grid">
            {capabilities.map(({ icon: Icon, title, description }) => (
              <article className="landing-capability" key={title}>
                <Icon size={25} strokeWidth={1.5} aria-hidden="true" />
                <h3>{title}</h3><p>{description}</p>
              </article>
            ))}
          </div>
        </section>

        <section className="landing-workflow" id="quy-trinh" aria-labelledby="workflow-title">
          <div className="landing-workflow-intro">
            <p className="landing-eyebrow">TỪ KHO ĐẾN KHÁCH HÀNG</p>
            <h2 id="workflow-title">Mỗi bước chuyển,<br />đều có dấu vết.</h2>
            <p>Thông tin theo cùng cây đàn qua tiếp nhận, lưu kho, sửa chữa và giao hàng. Mỗi bộ phận tiếp nối công việc từ dữ liệu chung.</p>
            <Link className="landing-text-link" to="/login">Bắt đầu công việc<ArrowRight size={19} aria-hidden="true" /></Link>
          </div>
          <ol className="landing-workflow-list">
            {workflow.map(({ icon: Icon, title, description }) => (
              <li key={title}><span className="landing-step-icon"><Icon size={22} strokeWidth={1.5} aria-hidden="true" /></span><div><h3>{title}</h3><p>{description}</p></div></li>
            ))}
          </ol>
        </section>

        <section className="landing-start landing-section" aria-labelledby="start-title">
          <div><p className="landing-eyebrow">SẴN SÀNG CHO NGÀY LÀM VIỆC</p><h2 id="start-title">Cùng đội ngũ, vào nhịp.</h2><p>Truy cập bằng tài khoản được cấp để bắt đầu công việc của bạn.</p></div>
          <Link className="landing-button" to="/login">{entryLabel}<ArrowRight size={19} aria-hidden="true" /></Link>
        </section>
      </main>
      <footer className="landing-footer"><span><Music2 size={18} aria-hidden="true" />PIANOBEAUTY · PMIMS</span><span>Hệ thống quản lý kho & vận hành nhạc cụ</span><a href="#landing-main">Về đầu trang ↑</a></footer>
    </div>
  );
}
